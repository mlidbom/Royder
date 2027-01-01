#nullable enable
using System;
using System.Linq;
using JetBrains.ReSharper.Feature.Services.Daemon;
using Newtonsoft.Json.Linq;

namespace Royder;

/// <summary>Inspection severities as the tools take and print them: "error", "warning", "suggestion", "hint", "info".</summary>
public static class Severities
{
   /// <summary>The severities a tool takes by their <see cref="Name"/>, as its <c>minSeverity</c>.</summary>
   static readonly Severity[] Parseable = { Severity.ERROR, Severity.WARNING, Severity.SUGGESTION, Severity.HINT, Severity.INFO };

   /// <summary>The least severity that a call asks for with <c>minSeverity</c>, a warning when it gives none; or that it gives an unknown one.</summary>
   /// <remarks>Until 2027-01-01 an unknown one was taken as a warning without a word, and the answer left out what the caller asked for.</remarks>
   public static (Severity Minimum, string? Error) ReadMinimum(JObject arguments)
   {
      var given = arguments["minSeverity"]?.ToString();
      if(string.IsNullOrWhiteSpace(given)) return (Severity.WARNING, null);
      return Parse(given) is {} minimum ? (minimum, null) : (Severity.WARNING, $"minSeverity is {string.Join(", ", Parseable.Select(it => $"'{Name(it)}'"))}, not '{given}'.");
   }

   /// <summary>The severity whose <see cref="Name"/> <paramref name="name"/> is, in any case; nothing for an empty or unknown name.</summary>
   static Severity? Parse(string? name) =>
      Parseable.Where(it => Name(it).Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase)).Select(it => (Severity?)it).FirstOrDefault();

   public static string Name(Severity severity) =>
      severity switch
      {
         Severity.ERROR       => "error",
         Severity.WARNING     => "warning",
         Severity.SUGGESTION  => "suggestion",
         Severity.HINT        => "hint",
         Severity.INFO        => "info",
         Severity.DO_NOT_SHOW => "none",
         _                    => "unknown"
      };

   /// <summary>
   ///   Whether <paramref name="severity"/> is <paramref name="minimum"/> or more important. The enum is ordered by
   ///   importance (DO_NOT_SHOW &lt; INFO &lt; HINT &lt; SUGGESTION &lt; WARNING &lt; ERROR).
   /// </summary>
   public static bool AtLeast(Severity severity, Severity minimum) => (int)severity >= (int)minimum;
}
