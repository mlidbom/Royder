#nullable enable
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>The arguments that <paramref name="tool"/> takes, as <paramref name="schema"/>, its definition's <c>inputSchema</c>, describes them to MCP clients.</summary>
/// <remarks>
///   <para>
///     Until 2027-01-01 an argument that the tool doesn't have was ignored, and the caller believed that it had an effect.
///     With <c>dryRun: true</c>, which <c>format_file</c>, <c>fix_usings</c>, <c>generate_members</c> and
///     <c>apply_quick_fix</c> don't have, those made their edits, and Rider wrote them to disk seconds after the answer.
///   </para>
///   <para>
///     Until 2027-01-01 a null, or a value of another type, was answered with what Newtonsoft.Json threw as the tool read it,
///     such as "InvalidCastException: Null object cannot be converted to a value type", which doesn't name the argument.
///   </para>
///   <para>Shared with the standalone primary, which compiles it in, for the tools that it answers itself.</para>
/// </remarks>
public sealed class ToolInputSchema(string tool, JObject? schema)
{
   readonly string _tool = tool;
   readonly JObject? _schema = schema;

   /// <summary>Why a call with <paramref name="arguments"/> is refused, as <see cref="Read(JObject)"/> says it; null when it isn't.</summary>
   public string? GetValidationError(JObject arguments) => Read(arguments).Error;

   /// <summary>
   ///   The arguments of a call as the tool reads them: those that are given, each of its type in the schema, in the items of
   ///   <c>symbols</c> and the like too. Or, in one line, an argument that the tool doesn't have, with what it takes, or one
   ///   that is of another type.
   /// </summary>
   public (JObject Arguments, string? Error) Read(JObject given) => Read(given, _schema, path: "");

   (JObject Arguments, string? Error) Read(JObject given, JToken? schema, string path)
   {
      // Without properties it is a map, such as the resolutions of fix_usings, whose names are the caller's own.
      if(schema?["properties"] is not JObject taken) return (given, null);

      var arguments = new JObject();
      var unknown = new List<string>();
      string? error = null;
      foreach(var argument in given.Properties())
      {
         if(taken[argument.Name] is not {} type)
         {
            if(argument.Value.Type != JTokenType.Null) unknown.Add(argument.Name);
         }
         else if(TypeIn(type).IsGiven(argument.Value))
         {
            (arguments[argument.Name], var invalid) = ReadValue(argument.Value, type, path + argument.Name);
            error ??= invalid;
         }
      }

      return (arguments, unknown.Count > 0 ? Refusal(unknown, taken, path) : error);
   }

   (JToken Value, string? Error) ReadValue(JToken given, JToken schema, string path)
   {
      var type = TypeIn(schema);
      switch(type.Convert(given))
      {
         case null:         return (given, $"{_tool}: '{path}' must be {type}, not {Excerpt(given)}.");
         case JObject item: return Read(item, schema, $"{path}.");
         case JArray items:
            var read = items.Select((item, index) => ReadItem(item, schema["items"], $"{path}[{index}].")).ToList();
            return (new JArray(read.Select(it => it.Item)), read.Select(it => it.Error).FirstOrDefault(it => it != null));
         case {} value: return (value, null);
      }
   }

   (JToken Item, string? Error) ReadItem(JToken given, JToken? schema, string path) => given is JObject arguments ? Read(arguments, schema, path) : (given, null);

   static ToolArgumentType TypeIn(JToken schema) => new((string?)schema["type"]);

   static string Excerpt(JToken value)
   {
      const int longest = 60;
      var text = value.ToString(Formatting.None);
      return text.Length > longest ? text.Remove(longest) + "…" : text;
   }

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
