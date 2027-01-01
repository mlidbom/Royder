#nullable enable

namespace Royder.Tools;

/// <summary>The <c>symbols</c> argument, with which a tool that takes a symbol takes several in one call, a <see cref="ToolBatch"/>.</summary>
static class SymbolsArgument
{
   /// <summary>The argument as a tool's input schema describes it, where the tool takes the symbols <paramref name="purpose"/>, such as "to find usages for".</summary>
   public static object GetSchema(string purpose) =>
      new
      {
         type = "array",
         description = $"Array of symbols {purpose} in batch. Each item is an object with symbolName/kind or filePath/line/column. Results are concatenated with separators.",
         items = new
                 {
                    type = "object",
                    properties = new
                                 {
                                    symbolName = new { type = "string", description = "Symbol name" },
                                    kind = new { type = "string", description = "Symbol kind filter" },
                                    filePath = new { type = "string", description = "File path" },
                                    line = new { type = "integer", description = "1-based line" },
                                    column = new { type = "integer", description = "1-based column" }
                                 }
                 }
      };
}
