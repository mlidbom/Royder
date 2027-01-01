using Compze.Must;
using Compze.xUnitBDD;
using Royder.DevelopmentEnvironment.ToolCallRecords;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Serving.ToolCallRecords;

public class When_a_call_is_refused_for_an_argument_its_tool_does_not_have(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly ToolCallRecord _record = sandbox.RecordsOfTheCallsMadeBy(() => sandbox.McpServer.Refusal("find_usages", new { symbolName = "Shapes.Circle", depth = 1 })).Single();

   [XF] public void its_record_says_that_it_was_answered_with_an_error() => _record.Error.Must().BeTrue();
}
