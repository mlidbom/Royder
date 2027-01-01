using Compze.Must;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Inspections;

public class When_the_least_severity_is_no_severity(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   const string Expected = "minSeverity is 'error', 'warning', 'suggestion', 'hint', 'info', not 'suggestions'.";

   [XF] public void get_diagnostics_says_which_there_are() =>
      _sandbox.McpServer.CallTool("get_diagnostics", new { filePath = "Shapes/Circle.cs", minSeverity = "suggestions" }).Must().Contain(Expected);

   [XF] public void so_does_inspect_code() =>
      _sandbox.McpServer.CallTool("inspect_code", new { filePath = "Shapes/Circle.cs", minSeverity = "suggestions" }).Must().Contain(Expected);
}
