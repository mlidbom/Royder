using Compze.Must;
using Compze.xUnitBDD;
using Xunit;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Serving.WithAPeer;

[Collection(nameof(WithThePeerRider))]
public class When_a_call_of_the_peers_solution_has_an_argument_its_tool_does_not_have(TheSandboxWithTheFixtureSolution sandbox, ThePeerRider peer)
{
   readonly string _refusal = sandbox.McpServer.Refusal("list_symbols_in_file", new { filePath = peer.PathOf("Shapes/OnlyInThePeer.cs"), maxResults = 5 });

   [XF] public void the_peers_refusal_reaches_the_caller() => _refusal.Must().Contain("list_symbols_in_file has no argument 'maxResults'. It takes filePath,");
}

/// <summary>Two solutions are open, and the caller learns only from the argument's name why its file didn't pick one of them.</summary>
[Collection(nameof(WithThePeerRider))]
public class When_a_call_that_names_no_solution_misspells_filePath(TheSandboxWithTheFixtureSolution sandbox, ThePeerRider peer)
{
   readonly string _refusal = sandbox.McpServer.Refusal("list_symbols_in_file", new { file_path = peer.PathOf("Shapes/OnlyInThePeer.cs") });

   [XF] public void the_refusal_names_the_argument_and_then_the_solutions_to_choose_from() =>
      _refusal.Must().StartWith("list_symbols_in_file has no argument 'file_path'. It takes filePath,").Contain("Multiple solutions are open");
}
