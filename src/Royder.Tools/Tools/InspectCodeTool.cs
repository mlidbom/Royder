#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JetBrains.Application.Progress;
using JetBrains.Application.Threading.Tasks;
using JetBrains.DocumentModel;
using JetBrains.Lifetimes;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Daemon.SolutionAnalysis;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>
///   inspect_code: ReSharper's inspections over files, folders, projects or the solution, run by the engine of Rider's
///   Inspect Code (<see cref="CollectInspectionResults"/>), in parallel and against Rider's live model: what
///   <c>jb inspectcode</c> does headless, without loading the solution again.
/// </summary>
/// <remarks>
///   <para>
///     The engine runs the files on worker threads, under read locks of its own, after committing documents, and
///     terminates the lifetime it is given when it's done. It's started on the main thread, as Rider's action starts it.
///   </para>
///   <para>
///     With current results for every requested file, <see cref="CollectInspectionResults.RunGlobalInspections"/> takes
///     saved issues and runs global usage inspections such as <c>UnusedMember.Global</c>.
///     <see cref="SolutionInspection"/> requests fresh results after a reload. Without them, or when
///     <see cref="CorruptedCaches"/> reports corruption, <see cref="CollectInspectionResults.RunLocalInspections"/>
///     runs the file daemon on every requested file.
///   </para>
///   <para>
///     Measured on Deskmancer, 1,749 files, in the sandbox (2026-11-15): 5.5 s with solution-wide analysis complete,
///     1,111 issues at warning; the main thread's watchdog reported nothing. Right after the solution opened, with that
///     analysis still running, the file daemon got through 1,140 files in the 100 s.
///   </para>
/// </remarks>
public sealed class InspectCodeTool : IMcpAsyncTool, IMcpExpandableTool
{
   /// <summary>Within the host's 120 seconds per call, for a caller that waits longer than that.</summary>
   static readonly TimeSpan LongestInspection = TimeSpan.FromSeconds(100);

   /// <summary>The time before the caller's deadline left for ending the inspection and writing the answer.</summary>
   static readonly TimeSpan ForTheAnswer = TimeSpan.FromSeconds(5);

   const int DefaultMaxResults = 200;

   readonly ISolution _solution;

   public InspectCodeTool(ISolution solution) => _solution = solution;

   public string Name => "inspect_code";
   public ToolAnnotations Annotations => ToolAnnotations.ReadOnly;

   public string Description =>
      "Run ReSharper's inspections over files, folders, projects or the whole solution, as Rider's Inspect Code does, " +
      "in parallel and against Rider's live model: the whole-solution sweep without jb inspectcode. Pass files, folders " +
      "or project files in 'filePaths' (or one in 'filePath'); none inspects the solution. Pass 'changedSince' (a git " +
      "ref) or 'changed: true' to inspect every source file changed since then, committed or not, and untracked ones. " +
      "Filter with minSeverity " +
      "('error'|'warning'|'suggestion'|'hint', default 'warning') and inspectionIds. Prints the count per inspection, " +
      "then rg-style 'line:column severity id: message' lines per file, up to maxResults. Stops 5 s before the caller's " +
      "deadline, about 50 s after the call, and answers what it inspected by then: call again for the rest, which gets further each time. After a reload it requests fresh " +
      "solution-wide analysis of the files. If unavailable, it inspects locally and omits global inspections such as " +
      "UnusedMember.Global. The answer says which ran. Issues are as Inspect Code reports them: some " +
      "inspections report once per declaration where get_diagnostics reports each occurrence.";

   public object InputSchema => new
                                {
                                   type = "object",
                                   properties = new
                                                {
                                                   filePath = new { type = "string", description = "A file, folder or project file to inspect." },
                                                   filePaths = new { type = "array", items = new { type = "string" }, description = "Files, folders or project files to inspect. None: the whole solution." },
                                                   changedSince = new { type = "string", description = "Inspect every source file changed since this git ref (committed or not) plus untracked ones, e.g. 'HEAD', 'origin/main'." },
                                                   changed = new { type = "boolean", description = "Shorthand for changedSince: 'HEAD': every modified or untracked source file." },
                                                   minSeverity = new { type = "string", description = "'error', 'warning' (default), 'suggestion' or 'hint'." },
                                                   inspectionIds = new { type = "array", items = new { type = "string" }, description = "Only these inspections, such as 'UnusedVariable'." },
                                                   maxResults = new { type = "integer", description = $"Issue lines to print; the rest are counted. Default {DefaultMaxResults}." }
                                                }
                                };

   object IMcpTool.Execute(JObject arguments) => throw new InvalidOperationException("Use the asynchronous tool dispatcher.");

   public JObject Expand(JObject arguments) => ChangedSinceArgument.Expand(arguments, _solution);

   internal static string CannotInspect(JObject arguments, string reason)
   {
      var paths = FileArguments.Of(arguments);
      var orCheckThem = paths.Count == 0 ? "" : $", or check a file with get_diagnostics. Not inspected: {CappedList.Inline(paths)}";
      return $"WARNING: Nothing was inspected: {reason} Call again{orCheckThem}.";
   }

   public async Task<object> ExecuteAsync(JObject arguments, McpToolExecution execution)
   {
      var paths = (arguments["filePaths"] as JArray)?.Select(it => it.ToString()).ToList() ?? [];
      if(arguments["filePath"]?.ToString() is { Length: > 0 } single) paths.Add(single);
      var (minSeverity, unknownSeverity) = Severities.ReadMinimum(arguments);
      if(unknownSeverity != null) return new { error = unknownSeverity };
      var inspectionIds = (arguments["inspectionIds"] as JArray)?.Select(it => it.ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase);
      var maxResults = arguments["maxResults"]?.Value<int>() ?? DefaultMaxResults;

      // No changed files is no files, not the whole solution, which no paths would otherwise mean.
      var changedScope = ChangedSinceArgument.ScopeOf(arguments);
      if(changedScope != null && ChangedSinceArgument.ErrorOf(arguments) is { } changedError)
         return new { error = $"Cannot list files {changedScope}: {changedError}" };
      if(changedScope != null && paths.Count == 0)
         return $"{changedScope}: no changed source files";
      var scopeLabel = changedScope == null ? "" : changedScope + ": ";

      var analysis = new SolutionInspection(_solution);
      var scope = await execution.Read(() => FilesIn(paths)).ConfigureAwait(false);
      if(scope.Files.Count == 0)
         return new { error = scopeLabel + (scope.NotFound.Count > 0 ? "Nothing to inspect in " + Listed(scope.NotFound) : "The solution has no files to inspect.") };

      var budget = HowLongInspectingMayTake(execution);
      if(budget == TimeSpan.Zero)
         return scopeLabel + CannotInspect(arguments, "the deadline left no time for it.");

      var stopwatch = Stopwatch.StartNew();
      await analysis.Refresh(scope.Files, execution, budget).ConfigureAwait(false);
      var issues = new ConcurrentBag<InspectionIssue>();

      using var call = Lifetime.Define(Lifetime.Eternal, "Royder.inspect_code");
      var inspection = call.Lifetime.CreateNested();
      var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
      inspection.Lifetime.OnTermination(() => done.TrySetResult(true));

      void Keep(IPsiSourceFile? file, IssuePointer issue)
      {
         if(file != null && InspectionIssue.Of(file, issue) is {} kept && Severities.AtLeast(kept.Severity, minSeverity)
         && (inspectionIds == null || inspectionIds.Contains(kept.InspectionId)))
            issues.Add(kept);
      }

      string? whyLocal = null;

      await _solution.Locks.Tasks.StartNew(call.Lifetime,
                                           Scheduling.MainGuard,
                                           () =>
                                           {
                                              var engine = new CollectInspectionResults(_solution, inspection, new ProgressIndicator(inspection.Lifetime));
                                              var files = new Stack<IPsiSourceFile>(scope.Files);
                                              whyLocal = analysis.WhyLocal(scope.Files);
                                              if(whyLocal == null)
                                                 engine.RunGlobalInspections(SimpleTaskExecutor.Instance,
                                                                             files,
                                                                             found =>
                                                                             {
                                                                                foreach(var issue in found) Keep(issue.File.File, issue);
                                                                             });
                                              else
                                                 engine.RunLocalInspections(files,
                                                                            (file, found) =>
                                                                            {
                                                                               foreach(var issue in found) Keep(file, issue);
                                                                               scope.Inspected(file);
                                                                            });
                                           })
                     .ConfigureAwait(false);

      var finished = await Task.WhenAny(done.Task, Task.Delay(HowLongInspectingMayTake(execution), call.Lifetime)).ConfigureAwait(false) == done.Task;
      if(!finished) inspection.Terminate();

      if(analysis.Reloaded)
         return scopeLabel + CannotInspect(arguments, "Rider reloaded projects meanwhile.");

      if(!finished && issues.IsEmpty && scope.InspectedCount == 0)
         return scopeLabel + (whyLocal == null
                                 ? "WARNING: The inspection ran out of time. It had found no issue yet, and can't say which files it got to. Call again, or narrow the scope."
                                 : CannotInspect(arguments, "the deadline came first."));

      var answer = Answer(issues.ToList(), scope, whyLocal == null ? null : scope.InspectedCount, finished,
                          minSeverity, maxResults, stopwatch.Elapsed, whyLocal);
      return scopeLabel + answer + (finished || whyLocal == null ? "" : scope.NotInspected(SolutionRoot.Of(_solution)));
   }

   /// <summary>
   ///   How long the inspection may go on from now: until <see cref="ForTheAnswer"/> before the caller's deadline, so
   ///   that the caller gets what was inspected by then, and at most <see cref="LongestInspection"/>.
   /// </summary>
   /// <remarks>
   ///   Until 2026-12-11 it was 100 s whatever the deadline: an inspection of 270 changed files went on past the
   ///   standalone primary's 55 s, which answered that Rider hadn't answered, and its caller got none of the issues.
   /// </remarks>
   internal static TimeSpan HowLongInspectingMayTake(McpToolExecution execution)
   {
      var beforeTheDeadline = execution.LeftOfTheCallersDeadline - ForTheAnswer;
      return beforeTheDeadline < TimeSpan.Zero ? TimeSpan.Zero
             : beforeTheDeadline < LongestInspection ? beforeTheDeadline
             : LongestInspection;
   }

   /// <summary>
   ///   The answer to an inspection of <paramref name="scope"/>:the <paramref name="issues"/> it found at
   ///   <paramref name="minSeverity"/> or above, counted by inspection, and the first <paramref name="maxResults"/> of
   ///   them by file. Its first lines say how long it <paramref name="took"/>; whether it <paramref name="finished"/>, or
   ///   stopped having inspected <paramref name="inspected"/> files, a count it has only when it inspected them one by
   ///   one; and why the inspections that need solution-wide analysis weren't run, <paramref name="solutionWideAnalysis"/>,
   ///   null when they were.
   /// </summary>
   string Answer(List<InspectionIssue> issues,
                 Scope scope,
                 int? inspected,
                 bool finished,
                 Severity minSeverity,
                 int maxResults,
                 TimeSpan took,
                 string? solutionWideAnalysis)
   {
      var root = SolutionRoot.Of(_solution);
      var answer = new StringBuilder();
      var files = issues.Select(it => it.File).Distinct().Count();
      answer.Append($"{issues.Count} issues at {Severities.Name(minSeverity)} or above in {files} files; ");
      answer.Append(finished
                           ? $"inspected {scope.Files.Count} files in {Seconds(took)}."
                           : inspected is {} count
                              ? $"stopped after {Seconds(took)}, having inspected {count} of {scope.Files.Count} files."
                              : $"stopped after {Seconds(took)}, before every file was inspected: call again, or narrow the scope.").Append('\n');
      //bug: Not all of those inspections are left out. In the private Rider, which runs no solution-wide analysis, this line stood
      //   above UnusedMember.Global, "Method 'AppendFormatted' is never used", in Compze.Utilities'
      //   BoolAssert.AssertInterpolatedStringHandler.cs (2026-12-11). The method is used, by interpolated strings, which
      //   ReSharper's finder misses (HandlerCallsInInterpolatedStrings). In Royder.sln it stood above 4 (2027-01-01): a method that
      //   nothing used, a type that the host creates by its name, a property that only Royder.Primary uses, which compiles its
      //   file too, and a method that only a sproj outside the solution called. With that sproj in the solution, the last one went
      //   away: so ReSharper looks for usages in the whole solution there, without the analysis. Find out which .Global
      //   inspections it runs so, and how, and correct this line and the tool's description.
      answer.Append(solutionWideAnalysis == null
                           ? "With solution-wide analysis: its inspections, such as UnusedMember.Global, are in."
                           : $"Solution-wide analysis {solutionWideAnalysis}, so its inspections, such as UnusedMember.Global, are left out.").Append('\n');
      if(scope.NotFound.Count > 0)
         answer.Append("Nothing to inspect in " + Listed(scope.NotFound)).Append('\n');
      if(issues.Count == 0) return answer.ToString().TrimEnd();

      answer.Append("by inspection:").Append('\n');
      foreach(var group in issues.GroupBy(it => (it.InspectionId, it.Severity)).OrderByDescending(it => it.Count()).ThenBy(it => it.Key.InspectionId, StringComparer.Ordinal))
         answer.Append($"  {group.Count(),5} {Severities.Name(group.Key.Severity)} {group.Key.InspectionId}").Append('\n');

      var printed = 0;
      foreach(var file in issues.GroupBy(it => it.File).OrderBy(it => it.Key, StringComparer.OrdinalIgnoreCase))
      {
         if(printed >= maxResults) break;
         answer.Append(root.Relative(file.Key)).Append('\n');
         InspectionIssue.AppendNotes(answer, file);
         foreach(var issue in file.OrderBy(it => it.Line).ThenBy(it => it.Column))
         {
            if(printed++ >= maxResults) break;
            answer.Append($"  {issue.Text}").Append('\n');
         }
      }

      if(issues.Count > maxResults)
         answer.Append($"({issues.Count - maxResults} more issues not printed: raise maxResults, or narrow with filePaths or inspectionIds)").Append('\n');
      return answer.ToString().TrimEnd();
   }

   /// <summary>The first few of <paramref name="paths"/>, and how many more: changed files in no project of the solution can be many.</summary>
   static string Listed(IReadOnlyList<string> paths) =>
      string.Join(", ", paths.Take(5)) + (paths.Count > 5 ? $", +{paths.Count - 5} more" : "");

   static string Seconds(TimeSpan time) => time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";

   sealed class Scope(List<IPsiSourceFile> files, List<string> notFound)
   {
      readonly ConcurrentDictionary<IPsiSourceFile, bool> _inspected = new();
      readonly Dictionary<IPsiSourceFile, string> _paths = files.ToDictionary(it => it, it => it.GetLocation().FullPath);
      public List<IPsiSourceFile> Files { get; } = files;
      public List<string> NotFound { get; } = notFound;
      public int InspectedCount => _inspected.Count;
      public void Inspected(IPsiSourceFile file) => _inspected.TryAdd(file, true);

      /// <summary>
      ///   What to do about the files that the inspection stopped before, other than generated ones: their list, when it is
      ///   short enough to pass to <c>get_diagnostics</c>.
      /// </summary>
      /// <remarks>
      ///   <para>
      ///     ReSharper is quick with a file that it has inspected before, so each call gets further. Right after the private
      ///     Rider had opened Royder.sln, a call inspected 79 of its 639 files, the next 297, the third all in 42 seconds, and
      ///     the fourth all in 6 (2027-01-01).
      ///   </para>
      ///   <para>
      ///     Until 2027-01-01 it listed them all, as files whose results may be stale: 31,000 characters for the second of
      ///     those calls, with the DLLs and the generated files of the sprojs among them.
      ///   </para>
      /// </remarks>
      public string NotInspected(SolutionRoot root)
      {
         var files = _paths.Where(it => !_inspected.ContainsKey(it.Key) && !it.Key.Properties.IsGeneratedFile).Select(it => root.Relative(it.Value)).ToList();
         return files.Count == 0                           ? ""
                : files.Count > CappedList.MaximumEntries ? $"\nWARNING: {files.Count} files were not inspected. Call again: each call gets further, as ReSharper is quick with the files it has inspected."
                                                          : $"\nWARNING: These files were not inspected. Call again, or check them with get_diagnostics:\n{string.Join("\n", CappedList.Lines(files))}";
      }
   }

   /// <summary>
   ///   The source files of the projects, under the folders, and the files the paths name; every project's when there
   ///   are no paths. A project file stands for its project's files. Not those that ReSharper reads no code in, such as a
   ///   DLL or a script, nor those that a package adds to its users' sprojs, unless a path names one.
   /// </summary>
   Scope FilesIn(IReadOnlyCollection<string> paths)
   {
      var all = _solution.GetAllProjects()
                         .Where(it => !it.ProjectFileLocation.IsEmpty)
                         .SelectMany(project => project.GetAllProjectFiles().Select(file => (Project: project, Source: file.ToSourceFile())))
                         .Where(it => it.Source != null && it.Source.IsValid() && it.Source.Properties.ShouldBuildPsi)
                         .GroupBy(it => it.Source!.GetLocation().FullPath, StringComparer.OrdinalIgnoreCase)
                         .Select(it => it.First())
                         .ToList();
      if(paths.Count == 0) return new Scope([.. all.Select(it => it.Source!).Where(it => !it.Properties.IsNonUserFile)], []);

      var root = SolutionRoot.Of(_solution);
      var files = new Dictionary<string, IPsiSourceFile>(StringComparer.OrdinalIgnoreCase);
      var notFound = new List<string>();
      foreach(var path in paths)
      {
         var full = Path.GetFullPath(root.Absolute(SolutionRoot.Trimmed(path)) ?? path);
         var matches = all.Where(it => string.Equals(it.Project.ProjectFileLocation.FullPath, full, StringComparison.OrdinalIgnoreCase)
                                    || IsInOrIs(it.Source!.GetLocation().FullPath, full))
                          .Where(it => IsTheUsersOrAt(full, it.Source!))
                          .ToList();
         if(matches.Count == 0) notFound.Add(path);
         foreach(var match in matches) files[match.Source!.GetLocation().FullPath] = match.Source!;
      }

      return new Scope([.. files.Values], notFound);

      static bool IsTheUsersOrAt(string path, IPsiSourceFile file) =>
         !file.Properties.IsNonUserFile || string.Equals(file.GetLocation().FullPath, path, StringComparison.OrdinalIgnoreCase);
   }

   static bool IsInOrIs(string path, string folderOrFile) =>
      string.Equals(path, folderOrFile, StringComparison.OrdinalIgnoreCase)
   || path.StartsWith(folderOrFile.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
