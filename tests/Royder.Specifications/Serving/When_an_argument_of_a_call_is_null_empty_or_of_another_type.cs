using Compze.Must;
using Compze.SystemBX;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Serving;

/// <summary>
///   Until 2027-01-01 the answer was what Newtonsoft.Json threw as the tool read the argument, such as "InvalidCastException:
///   Null object cannot be converted to a value type", and the aigent didn't learn which argument it was.
/// </summary>
public class When_an_argument_of_a_call_is_null_empty_or_of_another_type(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   const string Circle = "Shapes/Circle.cs";
   static readonly string[] ListOfKinds = ["type", "method"];

   [XF] public void each_tool_that_takes_a_position_says_that_a_null_line_is_missing() =>
      AnswersTo(new { filePath = Circle, line = (int?)null, column = 8 }).Must().Satisfy(it => it.All(answer => answer.Answer.ContainsOrdinal("'line' is missing: pass filePath, line and column")));

   [XF] public void each_says_so_of_an_empty_column_too() =>
      AnswersTo(new { filePath = Circle, line = 4, column = "" }).Must().Satisfy(it => it.All(answer => answer.Answer.ContainsOrdinal("'column' is missing: pass filePath, line and column")));

   [XF] public void a_call_that_names_nothing_learns_what_to_pass() =>
      Answer("find_usages", new {}).Must().Contain("'filePath' and 'line' and 'column' are missing: pass filePath, line and column, or symbolName.");

   [XF] public void a_line_before_the_first_is_answered_as_outside_every_file() =>
      Answer("get_symbol_info", new { filePath = Circle, line = 0, column = 1 }).Must().Contain("'line' and 'column' are 1-based: 0:1 is outside every file.");

   [XF] public void a_missing_column_in_the_position_of_get_diagnostics_is_named() =>
      Answer("get_diagnostics", new { filePath = Circle, position = new { line = 4, column = (int?)null } }).Must().Contain("'column' is missing: a position takes both.");

   [XF] public void a_line_that_is_no_number_is_refused_by_its_name() =>
      _sandbox.McpServer.Refusal("find_usages", new { filePath = Circle, line = "four", column = 8 }).Must().Be("find_usages: 'line' must be a whole number, not \"four\".");

   [XF] public void so_is_one_in_an_item_of_a_batch() =>
      _sandbox.McpServer.Refusal("find_usages", new { symbols = new object[] { new { symbolName = "Shapes.Circle" }, new { filePath = Circle, line = 4.5, column = 8 } } })
              .Must().Be("find_usages: 'symbols[1].line' must be a whole number, not 4.5.");

   [XF] public void a_list_where_the_tool_takes_a_string_is_refused() =>
      _sandbox.McpServer.Refusal("search_symbol", new { query = "Circle", kinds = ListOfKinds }).Must().Be("search_symbol: 'kinds' must be a string, not [\"type\",\"method\"].");

   [XF] public void an_item_of_another_type_is_refused_by_its_place_in_the_list() =>
      _sandbox.McpServer.Refusal("find_usages", new { symbols = new object?[] { new { symbolName = "Shapes.Circle" }, null } }).Must().Be("find_usages: 'symbols[1]' must be an object, not null.");

   [XF] public void a_number_too_large_for_any_line_is_refused_by_its_name() =>
      _sandbox.McpServer.Refusal("find_usages", new { filePath = Circle, line = UInt128.MaxValue, column = 8 }).Must().StartWith("find_usages: 'line' must be a whole number, not 3402823669");

   /// <summary>Taken as not given, it would have the tool make its edit.</summary>
   [XF] public void an_empty_dryRun_is_refused() =>
      _sandbox.McpServer.Refusal("rename_symbol", new { symbolName = "Shapes.Circle", newName = "Disk", dryRun = "" }).Must().Be("rename_symbol: 'dryRun' must be true or false, not \"\".");

   [XF] public void a_string_that_says_a_number_or_a_boolean_is_taken_as_one() =>
      Answer("find_usages", new { filePath = Circle, line = "4", column = "21", excludeTests = "true" }).Must().Contain("class Circle — ");

   [XF] public void any_other_argument_that_is_null_or_empty_counts_as_not_given() =>
      Answer("find_usages", new { symbolName = "Shapes.Circle", filePath = (string?)null, line = (int?)null, column = "", maxResults = (int?)null, excludeTests = (bool?)null, symbols = "", mode = (string?)null })
        .Must().Contain("class Circle — ");

   string Answer(string tool, object arguments) => _sandbox.McpServer.CallTool(tool, arguments);

   /// <summary>What each tool that takes a position answers to a call with <paramref name="position"/>.</summary>
   (string Tool, string Answer)[] AnswersTo(object position)
   {
      string[] tools = ["find_usages", "get_symbol_info", "find_implementations", "go_to_definition", "flow", "get_symbol_source", "list_quick_fixes", "apply_quick_fix", "complete_at"];
      return [.. tools.Select(it => (it, Answer(it, position)))];
   }
}
