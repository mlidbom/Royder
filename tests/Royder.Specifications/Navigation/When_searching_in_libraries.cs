using System.Text.RegularExpressions;
using Compze.Must;
using Compze.SystemBX;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Navigation;

/// <summary>Until 2027-01-01 a compiled type was listed without its namespace, and the aigent had to guess the name that the other tools need.</summary>
public partial class When_searching_in_libraries(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly TheSandboxWithTheFixtureSolution _sandbox = sandbox;
   readonly string _types = sandbox.McpServer.CallTool("search_symbol", new { query = "MemoryStream", kinds = "type", includeLibraries = true });
   readonly string _members = sandbox.McpServer.CallTool("search_symbol", new { query = "MemoryStream.ToArray", includeLibraries = true });
   readonly string _constructors = sandbox.McpServer.CallTool("search_symbol", new { query = "MemoryStream.ctor", includeLibraries = true });

   [XF] public void a_type_is_listed_by_its_full_name() => _types.Must().Contain("class System.IO.MemoryStream — [assembly ");

   [XF] public void so_is_a_member() => _members.Must().Contain("method System.IO.MemoryStream.ToArray — [assembly ");

   [XF] public void every_name_listed_is_one_that_get_symbol_info_finds() =>
      NamesIn(_types).Concat(NamesIn(_members)).Concat(NamesIn(_constructors))
                     .Select(name => (Name: name, Info: _sandbox.McpServer.CallTool("get_symbol_info", new { symbolName = name })))
                     .Where(it => it.Info.ContainsOrdinal("Symbol not found") || it.Info.ContainsOrdinal("Ambiguous symbol"))
                     .ToList().Must().BeEmpty();

   static IEnumerable<string> NamesIn(string answer) => ListedSymbol().Matches(answer).Select(it => it.Groups["name"].Value);

   [GeneratedRegex(@"^\w[\w ]* (?<name>\S+) — \[assembly ", RegexOptions.Multiline)]
   private static partial Regex ListedSymbol();
}
