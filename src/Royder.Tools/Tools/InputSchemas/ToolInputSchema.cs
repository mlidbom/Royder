#nullable enable
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Royder.Tools.InputSchemas;

/// <summary>
///   The arguments that <paramref name="tool"/> takes, as <paramref name="schema"/>, its definition's <c>inputSchema</c>,
///   describes them to MCP clients.
/// </summary>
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
///   <para>Shared with the standalone primary, which compiles this namespace in, for the tools that it answers itself.</para>
/// </remarks>
public sealed class ToolInputSchema(string tool, JObject? schema)
{
   readonly JObject? _schema = schema;
   readonly ToolArgumentRefusals _refusals = new(tool, schema?["properties"] as JObject);

   /// <summary>Why a call with <paramref name="arguments"/> is refused, as <see cref="Read"/> says it; null when it isn't.</summary>
   public string? GetValidationError(JObject arguments) => Read(arguments).Error;

   /// <summary>
   ///   The arguments of a call as the tool reads them: those that are given, each of its type in the schema, in the items of
   ///   <c>symbols</c> and the like too. Or, in one line, an argument that the tool doesn't have, with what it takes, or one
   ///   that is of another type.
   /// </summary>
   public (JObject Arguments, string? Error) Read(JObject given) => ReadObject(given, _schema, path: "");

   (JObject Arguments, string? Error) ReadObject(JObject given, JToken? schema, string path)
   {
      // Without properties it is a map, such as the resolutions of fix_usings, whose names are the caller's own.
      if(schema?["properties"] is not JObject taken) return (given, null);

      var unknown = UnknownIn(given, taken);
      if(unknown.Count > 0) return (given, _refusals.Unknown(unknown, taken, path));

      var arguments = new JObject();
      string? error = null;
      foreach(var argument in given.Properties())
      {
         if(taken[argument.Name] is not {} type || !TypeIn(type).IsGiven(argument.Value)) continue;
         (arguments[argument.Name], var invalid) = ReadValue(argument.Value, type, path + argument.Name);
         error ??= invalid;
      }

      return (arguments, error);
   }

   (JToken Value, string? Error) ReadValue(JToken given, JToken schema, string path)
   {
      var type = TypeIn(schema);
      switch(type.Convert(given))
      {
         case null:         return (given, _refusals.Mistyped(path, type, given));
         case JObject item: return ReadObject(item, schema, $"{path}.");
         case JArray items:
            var read = items.Select((item, index) => ReadItem(item, schema["items"], $"{path}[{index}]")).ToList();
            return (new JArray(read.Select(it => it.Item)), read.Select(it => it.Error).FirstOrDefault(it => it != null));
         case {} value: return (value, null);
      }
   }

   (JToken Item, string? Error) ReadItem(JToken given, JToken? schema, string path)
   {
      if(schema == null) return (given, null);
      var type = TypeIn(schema);
      // A batch of symbols takes a name for the object that holds it (ToolBatch).
      var standsForAnObject = type.IsAnObject && given.Type == JTokenType.String;
      if(standsForAnObject) return (given, null);
      if(!type.IsGiven(given) || type.Convert(given) is not {} item) return (given, _refusals.Mistyped(path, type, given));
      return item is JObject arguments ? ReadObject(arguments, schema, $"{path}.") : (item, null);
   }

   static List<string> UnknownIn(JObject given, JObject taken) =>
      [.. given.Properties().Where(it => taken[it.Name] == null && it.Value.Type != JTokenType.Null).Select(it => it.Name)];

   static ToolArgumentType TypeIn(JToken schema) => new((string?)schema["type"]);
}
