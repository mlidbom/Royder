#nullable enable
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>The arguments that <paramref name="tool"/> takes, as <paramref name="schema"/>, its definition's <c>inputSchema</c>, describes them to MCP clients.</summary>
/// <remarks>
///   <para>
///     Until 2027-01-01 an argument that the tool doesn't have was ignored, and the caller believed that it had an effect.
///     With <c>dryRun: true</c>, which <c>format_file</c>, <c>fix_usings</c>, <c>generate_members</c> and
///     <c>apply_quick_fix</c> don't have, those made their edits, and Rider wrote them to disk seconds after the answer.
///   </para>
///   <para>Shared with the standalone primary, which compiles it in, for the tools that it answers itself.</para>
/// </remarks>
public sealed class ToolInputSchema(string tool, JObject? schema)
{
   readonly string _tool = tool;
   readonly JObject? _schema = schema;

   /// <summary>
   ///   That the tool doesn't have one of <paramref name="arguments"/>, or an item of them such as one of <c>symbols</c>,
   ///   and what it takes; null when it has them all. An argument that is null isn't given.
   /// </summary>
   public string? GetValidationError(JObject arguments) => GetValidationError(arguments, _schema, path: "");

   string? GetValidationError(JObject arguments, JToken? schema, string path)
   {
      if(schema?["properties"] is not JObject taken) return null;

      var given = arguments.Properties().Where(it => it.Value.Type != JTokenType.Null).ToList();
      var unknown = given.Select(it => it.Name).Where(it => taken[it] == null).ToList();
      return unknown.Count > 0
                ? Refusal(unknown, taken, path)
                : given.Select(it => GetItemsValidationError(it.Value, taken[it.Name]!, path + it.Name)).FirstOrDefault(it => it != null);
   }

   string? GetItemsValidationError(JToken value, JToken schema, string path) =>
      value switch
      {
         JObject item => GetValidationError(item, schema, $"{path}."),
         JArray items => items.Select((item, index) => item is JObject arguments ? GetValidationError(arguments, schema["items"], $"{path}[{index}].") : null)
                              .FirstOrDefault(it => it != null),
         _ => null
      };

   string Refusal(IReadOnlyList<string> unknown, JObject taken, string path)
   {
      var refusal = $"{_tool} has no argument {Quoted(unknown.Select(it => path + it))}. ";
      if(path.Length == 0)
         return refusal + (taken.Count == 0 ? "It takes none." : $"It takes {Names(taken)}.");

      var argument = path.Split('[', '.')[0];
      var ofTheCall = unknown.Where(it => _schema!["properties"]![it] != null).ToList();
      return refusal + (ofTheCall.Count > 0 ? $"Pass {Quoted(ofTheCall)} beside '{argument}', for the whole call. " : "") + $"'{path.TrimEnd('.')}' takes {Names(taken)}.";
   }

   static string Names(JObject properties) => string.Join(", ", properties.Properties().Select(it => it.Name));

   static string Quoted(IEnumerable<string> names) => string.Join(" or ", names.Select(it => $"'{it}'"));
}
