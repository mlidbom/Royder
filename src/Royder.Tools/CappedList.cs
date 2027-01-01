#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Royder;

/// <summary>
///   A list in an answer, of files or the like, cut to its first <see cref="MaximumEntries"/>: the reader pays for every
///   line, and hundreds tell it no more.
/// </summary>
static class CappedList
{
   public const int MaximumEntries = 20;

   /// <summary>The entries, each on a line, and how many more there are, followed by <paramref name="whereToSeeThemAll"/> if given.</summary>
   public static IEnumerable<string> Lines(IReadOnlyCollection<string> entries, string whereToSeeThemAll = "")
   {
      var lines = entries.Take(MaximumEntries).Select(it => $"  {it}");
      return entries.Count > MaximumEntries ? lines.Append($"  and {entries.Count - MaximumEntries} more{whereToSeeThemAll}") : lines;
   }

   /// <summary>The entries on one line: <c>a.cs, b.cs, and 12 more</c>.</summary>
   public static string Inline(IReadOnlyCollection<string> entries) =>
      string.Join(", ", entries.Take(MaximumEntries)) + (entries.Count > MaximumEntries ? $", and {entries.Count - MaximumEntries} more" : "");
}
