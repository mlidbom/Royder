#nullable enable
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>
///   The files a tool call names, by the argument names every tool shares: <c>filePath</c>, <c>filePaths</c> and
///   the <c>filePath</c> of each item of <c>symbols</c> or <c>renames</c>.
/// </summary>
public static partial class FileArguments
{
   /// <summary>The answer of a tool that takes files to a call that names none.</summary>
   public const string NoFile = "No file to work on: pass filePath, or several as filePaths.";

   public static IReadOnlyList<string> Of(JObject arguments) =>
      Tokens(arguments)
        .Select(x => x?.Type == JTokenType.String ? x.ToString() : null)
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Select(x => x!)
        .Distinct()
        .ToList();

   static IEnumerable<JToken?> Tokens(JObject arguments)
   {
      yield return arguments["filePath"];

      if(arguments["filePaths"] is JArray paths)
      {
         foreach(var path in paths)
            yield return path;
      }

      foreach(var key in new[] { "symbols", "renames" })
      {
         if(arguments[key] is JArray items)
            foreach(var item in items.OfType<JObject>())
               yield return item["filePath"];
      }
   }
}
