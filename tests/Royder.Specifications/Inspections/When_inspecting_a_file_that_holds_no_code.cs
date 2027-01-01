using Compze.Must;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Inspections;

/// <summary>
///   The <c>.editorconfig</c> that the build writes for a project, which the project lists beside its code, as it lists the
///   DLLs of its NuGet packages. Until 2027-01-01 <c>inspect_code</c> counted such files as inspected, and named them as files
///   to check with <c>get_diagnostics</c> when its time ran out.
/// </summary>
public class When_inspecting_a_file_that_holds_no_code(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   const string File = "Pigments/obj/Debug/net10.0/Pigments.GeneratedMSBuildEditorConfig.editorconfig";

   [XF] public void there_is_nothing_to_inspect() => _sandbox.McpServer.CallTool("inspect_code", new { filePath = File }).Must().Contain($"Nothing to inspect in {File}");
}
