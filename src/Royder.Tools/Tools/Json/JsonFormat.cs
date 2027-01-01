#nullable enable
using System;
using Newtonsoft.Json.Linq;

namespace Royder.Tools.Json;

/// <summary>
///   The JSON form of a tool's answer, which a call asks for with <c>format: "json"</c>: one JSON object, a contract
///   for programs that read the answer, such as the .NET Terminal Symbol Linker. The text form is for the agents that
///   read it, and free to change.
/// </summary>
/// <remarks>
///   A reader tells a server without the JSON form by its answer: a refusal of the argument, with <c>isError</c>, or text
///   from a build from before 2027-01-01, whose tools ignored an argument that they didn't have.
/// </remarks>
public static class JsonFormat
{
   /// <summary>Whether the call asks for the JSON form.</summary>
   public static bool IsAskedFor(JObject arguments) =>
      string.Equals(arguments["format"]?.ToString(), "json", StringComparison.OrdinalIgnoreCase);

   /// <summary>The <c>format</c> argument, as a tool's input schema describes it.</summary>
   public static object Argument => new
                                    {
                                       type = "string",
                                       description = "'json': one JSON object, for programs to read. Lines and columns are 1-based. "
                                                   + "A name is the bare C# identifier. A kind is one of: " + JsonNaming.Kinds + ". "
                                                   + "A failure is {\"error\": ...}, and so is a solution still loading or being indexed. "
                                                   + "Default: text."
                                    };
}
