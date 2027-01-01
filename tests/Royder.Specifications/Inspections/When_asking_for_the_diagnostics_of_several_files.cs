using System.Text.Json.Nodes;
using Compze.Must;
using Compze.SystemBX;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Inspections;

/// <summary>Aigents passed <c>filePaths</c>, as the tools beside it take it, and were answered "filePath is required" (2026-12-11).</summary>
public class When_asking_for_the_diagnostics_of_several_files(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _answer = sandbox.McpServer.CallTool("get_diagnostics", new { filePaths = new[] { "Shapes.Drawing/Exporting.cs", "Shapes/NoSuchFile.cs", "Shapes/Circle.cs" }, minSeverity = "hint" });

   [XF] public void each_has_a_section_with_its_diagnostics() =>
      _answer.Must().Contain("=== [1/3] Shapes.Drawing/Exporting.cs ===\nShapes.Drawing\\Exporting.cs — ").Contain("NotAccessedVariable.Compiler")
             .Contain("=== [3/3] Shapes/Circle.cs ===\nShapes\\Circle.cs — ");

   [XF] public void one_that_fails_keeps_none_of_the_others_from_answering() => _answer.Must().Contain("=== [2/3] Shapes/NoSuchFile.cs ===\nerror: ");
}

/// <summary>Its caller gives up after 4 seconds, and 5 are left for the answer: no file can be checked in time.</summary>
public class When_the_callers_deadline_leaves_no_time_for_the_diagnostics_of_several_files(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _answer = sandbox.McpServer.CallWithMeta("get_diagnostics",
                                                            new { filePaths = new[] { "Shapes/Circle.cs", "Shapes/Square.cs", "Shapes/Frame.cs" } },
                                                            new JsonObject { ["dev.magnus.royder/answerWithinSeconds"] = 4 }).Text;

   [XF] public void the_answer_names_the_first_that_was_not_checked_and_how_many_follow() =>
      _answer.Must().Be("Not checked, to answer before the caller gives up: Shapes/Circle.cs and the 2 after it. Call get_diagnostics again with the rest.");
}

public class When_asking_for_the_diagnostics_at_a_position_of_several_files(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   static readonly string[] Files = ["Shapes/Circle.cs", "Shapes/Square.cs"];

   [XF] public void it_says_to_pass_one_file() =>
      _sandbox.McpServer.CallTool("get_diagnostics", new { filePaths = Files, position = new { line = 1, column = 1 } })
              .Must().Contain("'position' is in one file: pass that file alone, as filePath.");
}

public class When_a_call_names_no_file(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   static readonly string[] Tools = ["get_diagnostics", "get_file_errors", "list_symbols_in_file", "fix_usings", "format_file", "apply_suggestions"];

   [XF] public void each_tool_that_takes_files_says_what_to_pass() =>
      Tools.Select(it => (Tool: it, Answer: _sandbox.McpServer.CallTool(it, new {})))
           .ToList().Must().Satisfy(it => it.All(tool => tool.Answer.ContainsOrdinal("No file to work on: pass filePath, or several as filePaths.")));
}
