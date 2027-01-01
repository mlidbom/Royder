using System.Text.Json.Nodes;
using Compze.Must;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Inspections;

public class When_the_deadline_leaves_no_time_for_inspection(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _answer = sandbox.McpServer.CallWithMeta("inspect_code",
      new { filePaths = new[] { "Shapes.Web/PictureFrame.cs", "Shapes.Drawing/Exporting.cs" } },
      new JsonObject { ["dev.magnus.royder/answerWithinSeconds"] = 5 }).Text;

   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   [XF] public void it_says_that_nothing_was_inspected_and_names_the_files() =>
      _answer.Must().Be("WARNING: Nothing was inspected: the deadline left no time for it. Call again, or check a file with get_diagnostics. "
                      + "Not inspected: Shapes.Web/PictureFrame.cs, Shapes.Drawing/Exporting.cs.");

   [XF] public void it_does_not_report_a_clean_inspection() => _answer.Must().NotContain("0 issues");

   /// <summary>Until 2027-01-01 it named them all, such as every file changed since a commit.</summary>
   [XF] public void of_more_than_20_files_it_names_the_first_20_and_counts_the_rest() =>
      _sandbox.McpServer.CallWithMeta("inspect_code",
                                      new { filePaths = Enumerable.Range(1, 25).Select(it => $"Shapes/File{it}.cs").ToArray() },
                                      new JsonObject { ["dev.magnus.royder/answerWithinSeconds"] = 5 }).Text
              .Must().EndWith("Shapes/File19.cs, Shapes/File20.cs, and 5 more.");
}
