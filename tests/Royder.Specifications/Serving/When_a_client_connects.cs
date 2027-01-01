using System.Text.Json;
using Compze.Must;
using Compze.xUnitBDD;
using Royder.DevelopmentEnvironment;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Serving;

public class When_a_client_connects(TheSandboxWithTheFixtureSolution sandbox)
{
   readonly JsonElement _result = sandbox.McpServer.Initialize();

   static string ThePluginsVersion { get; } = File.ReadLines(Path.Combine(RepositoryRoot.Folder, "rider-plugin", "gradle.properties"))
                                                  .Single(it => it.StartsWith(VersionProperty, StringComparison.Ordinal))[VersionProperty.Length..];

   const string VersionProperty = "pluginVersion=";

   [XF] public void it_answers_in_the_protocol_version_the_client_asked_for() => _result.GetProperty("protocolVersion").GetString().Must().Be("2025-03-26");

   [XF] public void it_gives_the_plugins_version() =>
      _result.GetProperty("serverInfo").GetProperty("version").GetString().Must().Be(ThePluginsVersion);

   [XF] public void it_says_it_tells_of_tool_list_changes() =>
      _result.GetProperty("capabilities").GetProperty("tools").GetProperty("listChanged").GetBoolean().Must().Be(true);

   /// <summary>From the tools build since 2026-11-14, so that changing it needs no Rider restart.</summary>
   [XF] public void its_usage_guide_names_the_tools_to_look_symbols_up_with_instead_of_text_search() =>
      _result.GetProperty("instructions").GetString().Must().Contain("go_to_definition, get_symbol_source, find_usages, not text search");

   [XF] public void the_whole_guide_fits_in_the_250_characters_codex_shows_before_tool_discovery() =>
      _result.GetProperty("instructions").GetString()!.Length.Must().BeLessThan(250);
}
