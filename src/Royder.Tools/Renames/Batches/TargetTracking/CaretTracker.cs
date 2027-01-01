#nullable enable
using JetBrains.DocumentModel;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Tree;
using Newtonsoft.Json.Linq;
using Royder.Tools;

namespace Royder.Renames.Batches.TargetTracking;

/// <summary>
///   Finds a target again by the caret the caller gave, its batch item's <c>filePath</c>, <c>line</c> and
///   <c>column</c>: the symbol at the caret's <see cref="RenameSite"/> now, if it is of the target's kind.
/// </summary>
/// <remarks>
///   For a target with no declaration to track, such as a named tuple element, whose rename starts from the caret
///   (<see cref="HeadlessTupleElementRename"/>). So <see cref="Current"/> also moves the item's caret to where the
///   site is now.
/// </remarks>
sealed class CaretTracker : SiteTracker
{
   readonly DeclaredElementType _kind;
   readonly JObject _item;

   CaretTracker(RenameSite caret, DeclaredElementType kind, JObject item) : base(caret)
   {
      _kind = kind;
      _item = item;
   }

   /// <summary>
   ///   A tracker of the caret <paramref name="item"/> gives for <paramref name="element"/>; null when it gives none, or
   ///   one at no node of a source file.
   /// </summary>
   public static CaretTracker? Of(ISolution solution, IDeclaredElement element, JObject item)
   {
      return PositionInFile.Resolve(solution, item).Position is {} caret && PsiHelpers.NodeAt(caret.File, caret.Offset) is {} node
                ? new CaretTracker(new RenameSite(caret.File, node.GetDocumentRange(), element is INamedTupleComponent), element.GetElementType(), item)
                : null;
   }

   public override IDeclaredElement? Current()
   {
      if(Site.Current is not {} range) return null;
      MoveTheCaret(range);
      var source = Site.Source;
      using var context = CompilationContexts.For(source);
      var node = PsiHelpers.NodeAt(source, range.TextRange.StartOffset);
      return node != null && RenameRequest.TargetAt(node) is {} named && named.GetElementType() == _kind ? named : null;
   }

   void MoveTheCaret(DocumentRange range)
   {
      var (line, column) = PsiHelpers.GetLineColumn(range.StartOffset);
      _item["line"] = line;
      _item["column"] = column;
   }
}
