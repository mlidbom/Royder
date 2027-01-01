using Compze.Must;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Navigation;

/// <summary>Aigents passed <c>symbols</c> to <c>get_symbol_source</c>, as the other tools that take a symbol take it, before it did (2026-12-09).</summary>
public class When_asking_for_the_source_of_several_symbols(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _answer = sandbox.McpServer.CallTool("get_symbol_source", new { symbols = new[] { new { symbolName = "Shapes.Square" }, new { symbolName = "Shapes.Circle" } } });

   [XF] public void each_has_a_section_with_its_source() =>
      _answer.Must().Contain("=== [1/2] Shapes.Square ===\nShapes.Square — ")
             .Contain("public double Area() => side * side;")
             .Contain("=== [2/2] Shapes.Circle ===\nShapes.Circle — ");
}

/// <summary>An aigent that fills in every argument passes an empty list beside the symbol it asks about.</summary>
public class When_asking_for_the_source_of_a_symbol_beside_an_empty_list_of_symbols(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly string _source = sandbox.McpServer.CallTool("get_symbol_source", new { symbolName = "Shapes.Square", symbols = Array.Empty<object>() });
   readonly string _definitionInTheJsonForm = sandbox.McpServer.CallTool("go_to_definition", new { symbolName = "Shapes.Square", symbols = Array.Empty<object>(), format = "json" });

   [XF] public void it_answers_that_symbol() => _source.Must().Contain("Shapes.Square — ").Contain("public double Area()");

   [XF] public void so_does_the_JSON_form_of_go_to_definition() => _definitionInTheJsonForm.Must().Contain("\"qualifiedName\": \"Shapes.Square\"");
}
