using Compze.Must;
using Compze.SystemBX;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Navigation;

/// <summary>
///   <c>Tokens.Coin</c> and <c>Projections.Tokens.Coin</c>, and .NET's <c>System.IDisposable</c> and the fixture solution's
///   <c>Projections.System.IDisposable</c>. Until 2027-01-01 the shorter of two such names was ambiguous, and no name
///   reached its symbol, or the library's wasn't found at all.
/// </summary>
public class When_a_symbols_whole_name_is_the_end_of_anothers(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;

   [XF] public void it_names_that_type() => InfoOf("Tokens.Coin").Must().Contain("Namesakes\\Coin.cs").NotContain("ProjectedCoin.cs").NotContain("Ambiguous");

   [XF] public void and_that_types_member() => InfoOf("Tokens.Coin.Worth").Must().Contain("Namesakes\\Coin.cs").NotContain("ProjectedCoin.cs").NotContain("Ambiguous");

   [XF] public void the_longer_name_names_the_other() => InfoOf("Projections.Tokens.Coin").Must().Contain("ProjectedCoin.cs");

   [XF] public void a_librarys_type_wins_over_one_in_source_whose_name_only_ends_with_its() => InfoOf("System.IDisposable").Must().Contain("Provides a mechanism for releasing unmanaged resources.");

   [XF] public void so_does_its_member() => InfoOf("System.IDisposable.Dispose").Must().Contain("containingType: System.IDisposable\n");

   [XF] public void the_end_that_both_names_share_is_ambiguous() => InfoOf("Coin").Must().Satisfy(it => it.ContainsOrdinal("Ambiguous symbol 'Coin': found 2 matches"));

   [XF] public void in_the_JSON_form_of_go_to_definition_it_is_that_symbol_alone() =>
      _sandbox.McpServer.Json("go_to_definition", new { symbolName = "Tokens.Coin", format = "json" })["declarations"]!.AsArray()
              .Select(it => (string?)it!["qualifiedName"]).Must().SequenceEqual(["Tokens.Coin"]);

   string InfoOf(string name) => _sandbox.McpServer.CallTool("get_symbol_info", new { symbolName = name });
}
