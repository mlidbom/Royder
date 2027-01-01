using System.Text.Json;
using Compze.Must;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Serving;

public class When_calling_a_tool_that_does_not_exist(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _refusal = sandbox.McpServer.Refusal("no_such_tool", new {});

   [XF] public void it_is_refused_as_an_unknown_tool() => _refusal.Must().Contain("Unknown tool: no_such_tool");
}

/// <summary>Until 2027-01-01 the refusal was "Unknown tool: ", without a name.</summary>
public class When_a_call_names_no_tool(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _refusal = sandbox.McpServer.Refusal(null, new {});

   [XF] public void it_is_refused_for_that() => _refusal.Must().Be("A tool name is required.");
}
