using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>
/// Runs the real ReSharper daemon inspection stages headlessly over a single file and reports
/// the resulting highlightings (severity, inspection id, message, quick-fix availability).
/// This is richer than <c>get_file_errors</c> (which only walks the PSI tree for syntax errors
/// and unresolved references) because it surfaces actual code-analysis inspections.
/// Read-only: it never mutates the PSI or documents.
/// </summary>
/// <remarks>
///   A file takes 0.7 seconds at the median, and one in ten over 5 (1,824 calls, December 2026). So each file of several is
///   read by itself, and those that the caller's deadline leaves no time for are answered as not checked: an answer after
///   the deadline would reach nobody, and lose the files already checked.
/// </remarks>
public class GetDiagnosticsTool : IMcpAsyncTool
{
   /// <summary>The time before the caller's deadline that is left for the answer.</summary>
   static readonly TimeSpan ForTheAnswer = TimeSpan.FromSeconds(5);

   readonly ISolution _solution;

   public GetDiagnosticsTool(ISolution solution) => _solution = solution;

   public string Name => "get_diagnostics";
   public ToolAnnotations Annotations => ToolAnnotations.ReadOnly;

   public string Description =>
      "Run ReSharper's daemon inspections on a file, or on several with 'filePaths', and report diagnostics: severity, inspection id, " +
      "message and position, one line each, marked when a quick-fix is available. Richer than get_file_errors " +
      "(which only finds syntax errors and unresolved references). " +
      "Filter with minSeverity ('error'|'warning'|'suggestion'|'hint', default 'warning'). " +
      "The default leaves out the suggestion and hint tiers, such as invert-if: pass 'hint' for every finding. " +
      "With one file, pass an optional position {line, column} to keep only the diagnostics covering that spot " +
      "(useful for explaining the error/warning under the cursor).";

   public object InputSchema => new
                                {
                                   type = "object",
                                   properties = new
                                                {
                                                   filePath = new
                                                              {
                                                                 type = "string",
                                                                 description = "Absolute path to the file to analyze"
                                                              },
                                                   filePaths = new
                                                               {
                                                                  type = "array",
                                                                  description = "Paths of several files to analyze, instead of 'filePath'. Files that the caller's deadline leaves no time for are named as not checked. For many files, inspect_code is faster.",
                                                                  items = new { type = "string" }
                                                               },
                                                   minSeverity = new
                                                                 {
                                                                    type = "string",
                                                                    description = "Minimum severity to report: 'error', 'warning', 'suggestion', or 'hint'. Default: 'warning'."
                                                                 },
                                                   position = new
                                                              {
                                                                 type = "object",
                                                                 description = "Optional position. When set, only diagnostics whose range covers this offset are returned (explain-error mode).",
                                                                 properties = new
                                                                              {
                                                                                 line = new { type = "integer", description = "1-based line number" },
                                                                                 column = new { type = "integer", description = "1-based column number" }
                                                                              }
                                                              }
                                                },
                                   required = Array.Empty<string>()
                                };

   object IMcpTool.Execute(JObject arguments) => throw new InvalidOperationException("Use the asynchronous tool dispatcher.");

   public async Task<object> ExecuteAsync(JObject arguments, McpToolExecution execution)
   {
      if(ToolBatch.Of(arguments, "filePaths", item: "filePath") is not {} batch)
         return await execution.Read(() => DiagnosticsOf(arguments)).ConfigureAwait(false);

      var files = batch.Items.ToList();
      if(files.Count > 1 && arguments["position"] != null)
         return new { error = "'position' is in one file: pass that file alone, as filePath." };

      var sections = await SectionsWithinTheDeadline(files, execution).ConfigureAwait(false);
      if(sections.Count < files.Count)
         sections.Add(NotChecked(files.Skip(sections.Count).ToList()));
      return string.Join("\n\n", sections);
   }

   /// <summary>The sections of the first of the <paramref name="files"/>: of as many as the caller's deadline leaves time for.</summary>
   async Task<List<string>> SectionsWithinTheDeadline(IReadOnlyList<ToolBatchItem> files, McpToolExecution execution)
   {
      var sections = new List<string>();
      foreach(var file in files)
      {
         var left = execution.LeftOfTheCallersDeadline - ForTheAnswer;
         if(left <= TimeSpan.Zero) break;
         // One that the deadline ends is stopped with the call's lifetime, once the call is answered.
         var checking = execution.Read(() => file.Section(file.Isolated(() => DiagnosticsOf(file.Arguments))));
         if(await Task.WhenAny(checking, Task.Delay(left, execution.Lifetime)).ConfigureAwait(false) != checking) break;
         sections.Add(await checking.ConfigureAwait(false));
      }

      return sections;
   }

   static string NotChecked(IReadOnlyList<ToolBatchItem> files) =>
      $"Not checked, to answer before the caller gives up: {files[0].Arguments["filePath"]}"
    + (files.Count > 1 ? $" and the {files.Count - 1} after it" : "")
    + ". Call get_diagnostics again with the rest.";

   object DiagnosticsOf(JObject arguments)
   {
      var filePath = arguments["filePath"]?.ToString();
      if(string.IsNullOrEmpty(filePath))
         return new { error = FileArguments.NoFile };

      var (minSeverity, unknownSeverity) = Severities.ReadMinimum(arguments);
      if(unknownSeverity != null)
         return new { error = unknownSeverity };

      // Optional position (explain-error mode)
      LineAndColumn at = null;
      if(arguments["position"] is JObject position)
      {
         (at, var invalid) = LineAndColumn.Read(position);
         if(at == null)
            return new { error = $"{invalid} Without a position, every diagnostic of the file is reported." };
      }

      var sourceFile = PsiHelpers.GetSourceFile(_solution, filePath);
      if(sourceFile == null)
         return new { error = PsiHelpers.ResolveFile(_solution, filePath).Error };

      // Resolve the document offset for position filtering, if requested.
      int? positionOffset = null;
      if(at != null && sourceFile.Document is {} document)
      {
         var (offset, positionError) = DocumentPositions.OffsetOf(document, at.Line, at.Column);
         if(positionError != null)
            return new { error = positionError };
         positionOffset = offset;
      }

      var settings = sourceFile.GetSettingsStoreWithEditorConfig(_solution);
      var mgr = _solution.GetComponent<HighlightingSettingsManager>();

      // Drive the real ReSharper daemon engine headlessly over this file via the shared collector
      // (DaemonProcessBase.DoHighlighting orchestration). We are already on the R# main thread under a
      // read lock with documents committed (see McpServerComponent), which is what the daemon requires.
      var collected = DaemonHighlightingCollector.Collect(_solution, sourceFile, settings);

      // A highlighting ReSharper fails to read costs only itself, or only the value it failed on, and the answer lists it.
      var issues = new List<InspectionIssue>();
      var unreadable = new SkippedElements();
      foreach(var info in collected)
      {
         var highlighting = info.Highlighting;
         var name = highlighting.GetType().Name;
         unreadable.Guard(() => name,
                          () =>
                          {
                             var severity = mgr.GetSeverity(highlighting, sourceFile, _solution, settings);
                             if(!Severities.AtLeast(severity, minSeverity)) return;

                             var range = info.Range;
                             if(!range.IsValid()) return;

                             // Position filtering (explain-error mode): keep only diagnostics covering the offset.
                             if(positionOffset.HasValue && (positionOffset.Value < range.StartOffset.Offset || positionOffset.Value > range.EndOffset.Offset))
                                return;

                             // CouldHavePopupQuickFix(IHighlighting) is an unreliable false-negative headless: it reported no fix for
                             // a NotAccessedField.Local warning that list_quick_fixes found 3 real fixes for. So the QuickFixTable
                             // enumerates the fixes, as list_quick_fixes does.
                             var message = unreadable.Read(() => $"the message of {name}", () => highlighting.ToolTip ?? highlighting.ErrorStripeToolTip)
                                        ?? "(ReSharper failed to read its message)";
                             //bug: Some quick-fixes ask ReSharper for runtime features, and no compilation context is set here. Rider's log
                             //   then gets the error that CompilationContexts.For prevents elsewhere: 8 in one run of the private Rider
                             //   (December 2026). Set the one of sourceFile.
                             var hasFix = unreadable.Read(() => $"the quick-fixes of {name}", () => DaemonHighlightingCollector.HasQuickFix(_solution, info));
                             if(InspectionIssue.At(sourceFile, range.StartOffset, severity, highlighting.GetConfigurableSeverityId() ?? name, message, hasFix) is {} issue)
                                issues.Add(issue);
                          });
      }

      var answer = new StringBuilder($"{SolutionRoot.Of(_solution).Relative(sourceFile.GetLocation().FullPath)} — ");
      answer.Append(issues.Count switch
      {
         0 => "no issues",
         1 => "1 issue",
         _ => $"{issues.Count} issues"
      });
      answer.Append($" at {Severities.Name(minSeverity)} or above");
      answer.Append(at != null ? $" at {at}\n" : "\n");

      InspectionIssue.AppendNotes(answer, issues);
      foreach(var issue in issues.OrderBy(it => it.Line).ThenBy(it => it.Column))
         answer.Append($"  {issue.Text}\n");

      if(collected.Incomplete != null)
         answer.Append($"{collected.Incomplete}\n");
      if(unreadable.Line != null)
         answer.Append($"{unreadable.Line}\n");

      return answer.ToString().TrimEnd();
   }
}
