#nullable enable
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>A position in a file as a tool call's arguments give it: a <c>line</c> and a <c>column</c>, both 1-based.</summary>
/// <remarks>
///   Every tool reads its position here. Until 2027-01-01 each read its own, and a null <c>line</c> or <c>column</c> was
///   answered with "ReSharper failed on find_usages: InvalidCastException: Null object cannot be converted to a value type".
/// </remarks>
public sealed class LineAndColumn
{
   LineAndColumn(int line, int column)
   {
      Line = line;
      Column = column;
   }

   public int Line { get; }

   public int Column { get; }

   /// <summary>
   ///   The position in the file that <paramref name="arguments"/> name; or what is missing or wrong in them, and what to pass:
   ///   <c>filePath, line and column</c>, <paramref name="orInstead"/>, such as <c>, or symbolName</c>.
   /// </summary>
   public static (LineAndColumn? Position, string? Error) ReadWithFile(JObject arguments, string orInstead = "") =>
      Read(arguments, ["filePath", "line", "column"], $"pass filePath, line and column{orInstead}");

   /// <summary>The position that <paramref name="position"/>, an argument with a line and a column alone, gives; or what is missing or wrong in it.</summary>
   public static (LineAndColumn? Position, string? Error) Read(JObject position) => Read(position, ["line", "column"], "a position takes both");

   static (LineAndColumn? Position, string? Error) Read(JObject arguments, string[] needed, string whatToPass)
   {
      var missing = needed.Where(it => string.IsNullOrEmpty(arguments[it]?.ToString())).Select(it => $"'{it}'").ToList();
      if(missing.Count > 0)
         return (null, $"{string.Join(" and ", missing)} {(missing.Count == 1 ? "is" : "are")} missing: {whatToPass}.");

      var position = new LineAndColumn(arguments["line"]!.Value<int>(), arguments["column"]!.Value<int>());
      return position.Line < 1 || position.Column < 1
                ? (null, $"'line' and 'column' are 1-based: {position} is outside every file.")
                : (position, null);
   }

   public override string ToString() => $"{Line}:{Column}";
}
