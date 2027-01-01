#nullable enable
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Royder.Tools.InputSchemas;

/// <summary>
///   Why a call of <paramref name="tool"/> is refused for its arguments, in one line that names them, and says what the tool
///   takes. <paramref name="takenByTheCall"/> are the properties of the tool's schema, by which an option of the whole call is
///   recognized in an item of its batch.
/// </summary>
sealed class ToolArgumentRefusals(string tool, JObject? takenByTheCall)
{
   const int LongestExcerpt = 60;

   readonly string _tool = tool;
   readonly JObject? _takenByTheCall = takenByTheCall;

   /// <summary>The argument at <paramref name="path"/>, such as <c>symbols[1].line</c>, is <paramref name="given"/>, which isn't of its <paramref name="type"/>.</summary>
   public string Mistyped(string path, ToolArgumentType type, JToken given) => $"{_tool}: '{path}' must be {type}, not {Excerpt(given)}.";

   /// <summary>
   ///   The <paramref name="names"/> aren't among the arguments <paramref name="taken"/> at <paramref name="path"/>, which
   ///   precedes each name: empty for the call's own arguments, else such as <c>position.</c> or <c>symbols[1].</c>.
   /// </summary>
   public string Unknown(IReadOnlyList<string> names, JObject taken, string path) =>
      $"{_tool} has no argument {Quoted(names.Select(it => path + it))}. "
    + (path.Length == 0 ? WhatTheCallTakes(taken) : $"{WhereToPassThoseOfTheCall(names, path)}'{path.TrimEnd('.')}' takes {Names(taken)}.");

   static string WhatTheCallTakes(JObject taken) => taken.Count == 0 ? "It takes none." : $"It takes {Names(taken)}.";

   string WhereToPassThoseOfTheCall(IReadOnlyList<string> names, string path)
   {
      var ofTheCall = names.Where(it => _takenByTheCall?[it] != null).ToList();
      return ofTheCall.Count == 0 ? "" : $"Pass {Quoted(ofTheCall)} beside '{ArgumentOfTheCallIn(path)}', for the whole call. ";
   }

   static string ArgumentOfTheCallIn(string path) => path.Split('[', '.')[0];

   static string Names(JObject properties) => string.Join(", ", properties.Properties().Select(it => it.Name));

   static string Quoted(IEnumerable<string> names) => string.Join(" or ", names.Select(it => $"'{it}'"));

   static string Excerpt(JToken value)
   {
      var text = value.ToString(Formatting.None);
      return text.Length > LongestExcerpt ? text.Remove(LongestExcerpt) + "…" : text;
   }
}
