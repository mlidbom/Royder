#nullable enable
using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using Newtonsoft.Json.Linq;

namespace Royder.Tools;

/// <summary>Where in a source file of the solution a tool call's <c>filePath</c>, <c>line</c> and <c>column</c> are.</summary>
sealed class PositionInFile(IPsiSourceFile file, IDocument document, LineAndColumn at, int offset)
{
   public IPsiSourceFile File { get; } = file;
   public IDocument Document { get; } = document;

   public LineAndColumn At { get; } = at;

   /// <summary>The position as an offset in the <see cref="Document"/>.</summary>
   public int Offset { get; } = offset;

   /// <summary>The position that <paramref name="arguments"/> name, or why they name none.</summary>
   public static (PositionInFile? Position, string? Error) Resolve(ISolution solution, JObject arguments)
   {
      var (at, invalid) = LineAndColumn.ReadWithFile(arguments);
      if(at == null) return (null, invalid);

      var found = PsiHelpers.ResolveFile(solution, arguments["filePath"]!.ToString());
      if(!found.IsFound) return (null, found.Error);

      var document = found.SourceFile.Document;
      var (offset, outside) = DocumentPositions.OffsetOf(document, at.Line, at.Column);
      return outside == null ? (new PositionInFile(found.SourceFile, document, at, offset), null) : (null, outside);
   }
}
