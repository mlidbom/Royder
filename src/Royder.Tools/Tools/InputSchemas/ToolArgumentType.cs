#nullable enable
using System;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Royder.Tools.InputSchemas;

/// <summary>
///   A type that <see cref="ToolInputSchema"/> gives an argument, by JSON schema's <paramref name="name"/> of it, such as
///   <c>integer</c>.
/// </summary>
/// <remarks>
///   Some clients pass every value as a string, such as <c>"12"</c> for a number, so a string that says a number or a boolean
///   is taken as one.
/// </remarks>
sealed class ToolArgumentType(string? name)
{
   readonly string? _name = name;

   public bool IsAnObject => _name == "object";

   /// <summary>Whether <paramref name="value"/> gives the argument: null doesn't, nor an empty string for a number or a list.</summary>
   /// <remarks>An empty string for a boolean is refused: taken as not given, an empty <c>dryRun</c> would have the tool make its edit.</remarks>
   public bool IsGiven(JToken value) =>
      value.Type != JTokenType.Null && (_name is "string" or "boolean" || value.Type != JTokenType.String || value.ToString().Length > 0);

   /// <summary><paramref name="value"/> as a value of this type, or null when it isn't one.</summary>
   public JToken? Convert(JToken value) =>
      _name switch
      {
         "integer" => Integer(value) is {} integer ? new JValue(integer) : null,
         "boolean" => Boolean(value) is {} boolean ? new JValue(boolean) : null,
         "array"   => value as JArray,
         "object"  => value as JObject,
         "string"  => value as JValue,
         _         => value
      };

   static int? Integer(JToken value) =>
      value.Type switch
      {
         JTokenType.Integer or JTokenType.Float => Integer(double.Parse(((JValue)value).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)),
         JTokenType.String                      => int.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer) ? integer : null,
         _                                      => null
      };

   static int? Integer(double number) => number is >= int.MinValue and <= int.MaxValue && Math.Floor(number).Equals(number) ? (int)number : null;

   static bool? Boolean(JToken value) =>
      value.Type switch
      {
         JTokenType.Boolean => value.Value<bool>(),
         JTokenType.String  => bool.TryParse(value.ToString(), out var boolean) ? boolean : null,
         _                  => null
      };

   public override string ToString() =>
      _name switch
      {
         "integer" => "a whole number",
         "boolean" => "true or false",
         "array"   => "an array",
         "object"  => "an object",
         _         => "a string"
      };
}
