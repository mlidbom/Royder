using Compze.Must;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Serving;

/// <summary>
///   An aigent misspells an argument, or passes one of another tool. Until 2027-01-01 it was ignored, and the aigent
///   believed that it had an effect.
/// </summary>
public class When_a_call_has_an_argument_its_tool_does_not_have(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   [XF] public void it_is_refused_with_the_arguments_name_and_what_the_tool_takes() =>
      RefusalOf("list_symbols_in_file", new { filePath = "Shapes/Circle.cs", maxResults = 5, kind = "method" })
        .Must().Be("list_symbols_in_file has no argument 'maxResults' or 'kind'. It takes filePath, filePaths, kinds, includeLocals, solutionName.");

   [XF] public void list_solutions_which_takes_none_is_refused_too() =>
      RefusalOf("list_solutions", new { query = "Shapes" }).Must().Be("list_solutions has no argument 'query'. It takes none.");

   [XF] public void an_option_of_the_call_in_an_item_of_its_symbols_is_refused_with_where_to_pass_it() =>
      RefusalOf("find_usages", new { symbols = new object[] { new { symbolName = "Shapes.Circle" }, new { symbolName = "Shapes.Square", maxResults = 5 } } })
        .Must().Be("find_usages has no argument 'symbols[1].maxResults'. Pass 'maxResults' beside 'symbols', for the whole call. "
                 + "'symbols[1]' takes symbolName, kind, filePath, line, column.");

   [XF] public void so_is_one_in_an_item_of_a_batch_of_renames() =>
      RefusalOf("rename_symbol", new { renames = new[] { new { symbolName = "Shapes.Palette", newName = "Paintbox", dryRun = true } } })
        .Must().Contain("rename_symbol has no argument 'renames[0].dryRun'. Pass 'dryRun' beside 'renames', for the whole call.");

   [XF] public void so_is_one_in_a_position() =>
      RefusalOf("get_diagnostics", new { filePath = "Shapes/Circle.cs", position = new { line = 4, col = 1 } })
        .Must().Be("get_diagnostics has no argument 'position.col'. 'position' takes line, column.");

   [XF] public void a_call_that_names_no_open_solution_is_refused_for_both() =>
      RefusalOf("list_symbols_in_file", new { file = "Shapes/Circle.cs", solutionName = "NoSuchSolution" })
        .Must().Contain("list_symbols_in_file has no argument 'file'. It takes filePath,")
        .Contain("Solution 'NoSuchSolution' not found");

   [XF] public void the_names_in_a_map_are_the_callers_own() =>
      _sandbox.McpServer.CallTool("fix_usings", new { filePath = "Shapes/Circle.cs", resolutions = new { ILogger = "Microsoft.Extensions.Logging" } })
              .Must().Contain("Circle.cs");

   string RefusalOf(string tool, object arguments) => _sandbox.McpServer.Refusal(tool, arguments);
}

/// <summary>
///   Each of these edits files and has no dry run. Until 2027-01-01 it made its edit, answered without an error, and Rider
///   wrote the file up to 4 seconds after the answer.
/// </summary>
public class When_an_edit_tool_without_a_dry_run_is_asked_for_one(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   [XF] public void format_file_refuses_it_and_formats_nothing() => RefusesAndChangesNothing("format_file", new { filePath = "Shapes/Square.cs", dryRun = true }, "Shapes.Square");

   [XF] public void fix_usings_refuses_it_and_adds_nothing() => RefusesAndChangesNothing("fix_usings", new { filePath = "Shapes/Square.cs", dryRun = true }, "Shapes.Square");

   [XF] public void generate_members_refuses_it_and_generates_nothing() =>
      RefusesAndChangesNothing("generate_members", new { symbolName = "Shapes.Square", kind = "equality-members", dryRun = true }, "Shapes.Square");

   [XF] public void apply_quick_fix_refuses_it_and_fixes_nothing() =>
      RefusesAndChangesNothing("apply_quick_fix", new { filePath = "Shapes.Drawing/Exporting.cs", line = 9, column = 9, index = 0, dryRun = true }, "Shapes.Drawing.Exporting");

   /// <summary>Rider's copy of the type is compared, which an edit changes before Rider writes the file.</summary>
   void RefusesAndChangesNothing(string tool, object arguments, string type)
   {
      var before = RidersCopy();
      _sandbox.McpServer.Refusal(tool, arguments).Must().Contain($"{tool} has no argument 'dryRun'.");
      RidersCopy().Must().Be(before);

      string RidersCopy() => _sandbox.McpServer.CallTool("get_symbol_source", new { symbolName = type });
   }
}
