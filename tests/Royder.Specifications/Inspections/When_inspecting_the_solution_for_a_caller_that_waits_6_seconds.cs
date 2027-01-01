using System.Diagnostics;
using System.Text.Json.Nodes;
using Compze.Must;
using Compze.SystemBX;
using Compze.xUnitBDD;
using Royder.DevelopmentEnvironment.Riders;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Inspections;

/// <summary>
///   An inspection of the whole solution whose caller gives up after 6 seconds, as the standalone primary gives a call
///   less than its 55 after a warm-up. The inspection stops before then, and answers what it inspected.
/// </summary>
/// <remarks>
///   Until 2026-12-11 an inspection went on for 100 s whatever its caller's deadline: one of 270 changed files went on
///   past the primary's 55 s, which answered that Rider hadn't answered, and its caller got none of the issues. The
///   fixture's inspection may finish within the 6 seconds: then it answers as finished.
/// </remarks>
public class When_inspecting_the_solution_for_a_caller_that_waits_6_seconds(TheSandboxWithTheFixtureSolution sandbox)
{
   static readonly RunOnce<(ToolAnswer Answer, TimeSpan AnsweredAfter)> Once = new();
   readonly (ToolAnswer Answer, TimeSpan AnsweredAfter) _the = Once.Result(() => Inspect(sandbox));

   [XF] public void it_answers_before_its_caller_gives_up() => _the.AnsweredAfter.Must().BeLessThan(TimeSpan.FromSeconds(6));

   /// <summary>Without a file checked, the deadline came during the inspection, or left no time to begin it, as on a busy machine.</summary>
   [XF] public void with_the_issues_it_found_or_a_warning_if_it_could_not_check_any_files() =>
      _the.Answer.Must().Satisfy(it => !it.IsError && (it.Text.ContainsOrdinal(" issues at hint or above in ") ||
                                                      it.Text.StartsWithOrdinal("WARNING: Nothing was inspected: the deadline came first. Call again.") ||
                                                      it.Text.StartsWithOrdinal("WARNING: Nothing was inspected: the deadline left no time for it. Call again.")));

   /// <summary>Until 2027-01-01 it named every file that it hadn't inspected, its sprojs' DLLs and generated files too.</summary>
   [XF] public void and_names_no_more_than_20_of_the_files_it_did_not_inspect() =>
      _the.Answer.Text.Must().Satisfy(it => !it.ContainsOrdinal("were not inspected") || it.Substring(it.IndexOfOrdinal("WARNING:")).Split('\n').Length <= 21);

   static (ToolAnswer, TimeSpan) Inspect(TheSandboxWithTheFixtureSolution sandbox)
   {
      var timer = Stopwatch.StartNew();
      var answer = sandbox.McpServer.CallWithMeta("inspect_code", new { minSeverity = "hint" }, new JsonObject { ["dev.magnus.royder/answerWithinSeconds"] = 6 });
      return (answer, timer.Elapsed);
   }
}
