#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Royder;

/// <summary>
///   A symbol as an agent writes it: <c>Type</c>, <c>Type.Member</c>, <c>Ns.Type.Member</c>, optionally with
///   generic arguments (<c>Wait&lt;M&gt;</c>, <c>List`1</c>), a parameter list (<c>Execute(int)</c>) or
///   <c>global::</c>. A constructor is <c>Type..ctor</c>, as <c>search_symbol</c> lists it.
/// </summary>
/// <remarks>
///   todo: Let a parameter list choose the overload it names. It is removed here, so <c>StringBuilder.Insert(int, string)</c>
///   stands for all 20 overloads of <c>Insert</c>, and only a position chooses one.
/// </remarks>
public sealed class SymbolName
{
   static readonly Regex Decorations = new Regex(@"<[^<>]*>|`\d+|\([^()]*\)$", RegexOptions.Compiled);

   /// <summary>A constructor's sname, which begins with a dot of its own.</summary>
   static readonly Regex Constructor = new Regex(@"(?<=\.)\.c?ctor$", RegexOptions.Compiled);

   SymbolName(IReadOnlyList<string> parts, StringComparison comparison)
   {
      Parts = parts;
      Comparison = comparison;
   }

   /// <summary>Its names between the dots, <c>Ns</c>, <c>Type</c> and <c>Member</c>, without generic arguments or parameters.</summary>
   public IReadOnlyList<string> Parts { get; }

   public StringComparison Comparison { get; }

   public string Short => Parts[Parts.Count - 1];

   /// <summary>
   ///   The type a member name is qualified with: <c>Type</c> in <c>Ns.Type.Member</c>.
   /// </summary>
   public string? Container => Parts.Count > 1 ? Parts[Parts.Count - 2] : null;

   public bool IsQualified => Parts.Count > 1;

   public string Text => string.Join(".", Parts);

   public SymbolName IgnoringCase => new SymbolName(Parts, StringComparison.OrdinalIgnoreCase);

   public static SymbolName? Parse(string? text)
   {
      if(string.IsNullOrWhiteSpace(text))
         return null;

      var bare = text!.Trim();
      if(bare.StartsWith("global::", StringComparison.Ordinal))
         bare = bare.Substring("global::".Length);

      // Nested generics strip inside out: Dictionary<string, List<int>> takes two passes.
      for(var previous = ""; previous != bare;)
      {
         previous = bare;
         bare = Decorations.Replace(bare, "").Trim();
      }

      var parts = PartsOf(bare);
      return parts.Length == 0 ? null : new SymbolName(parts, StringComparison.Ordinal);
   }

   /// <summary>The <see cref="Parts"/> of <paramref name="bare"/>, a name without generic arguments or parameters: a <see cref="Constructor"/>'s sname is one of them, with its dot.</summary>
   static string[] PartsOf(string bare)
   {
      var constructor = Constructor.Match(bare).Value;
      var rest = bare.Substring(0, bare.Length - constructor.Length);
      return rest.Split('.').Append(constructor).Select(it => it.Trim()).Where(it => it.Length > 0).ToArray();
   }

   public bool IsShort(string? name) =>
      string.Equals(name, Short, Comparison);

   /// <summary>Whether <paramref name="qualifiedName"/>, a fully qualified name, is this name, and not only ends with it.</summary>
   public bool IsExactly(string qualifiedName) => string.Equals(qualifiedName, Text, Comparison);

   /// <summary>
   ///   Whether a fully qualified name ends with this name on a dot boundary: <c>A.B.C</c> matches <c>B.C</c>,
   ///   <c>A.BC</c> does not.
   /// </summary>
   public bool Matches(string qualifiedName)
   {
      var text = Text;
      if(IsExactly(qualifiedName))
         return true;

      return qualifiedName.Length > text.Length
          && qualifiedName.EndsWith(text, Comparison)
          && qualifiedName[qualifiedName.Length - text.Length - 1] == '.';
   }
}
