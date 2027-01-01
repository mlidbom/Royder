using Compze.Must;
using Compze.xUnitBDD;
using static Royder.Specifications.TheFixtureSourceGenerator;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Navigation.GeneratedCode;

/// <summary>
///   browse_namespace's text form of Shapes, where <see cref="TheFixtureSourceGenerator"/> writes all of the type Ruler. Until
///   2027-01-01 it gave that type a line and no file: "class Ruler — :4".
/// </summary>
public class When_browsing_a_namespace_with_a_generated_type(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _answer = sandbox.McpServer.CallTool("browse_namespace", new { namespaceName = "Shapes" });

   [XF] public void the_type_is_in_its_generated_file() => _answer.Must().Contain($"\n  class Ruler — {FileNamed("Ruler.g.cs")}:4\n");
   [XF] public void a_type_of_the_solutions_own_code_is_in_its_file() => _answer.Must().Contain("\n  class Circle — Circle.cs:4\n");
}
