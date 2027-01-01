using System;
using System.Collections.Generic;
using Royder.Disk;

namespace Royder.Tools;

/// <summary>
///   An edit whose answer depends on which files moved after the save. Each item in a batch owns its moves.
/// </summary>
sealed class EditWithFileMoves(IReadOnlyList<FileMove> moves, Func<string> answer)
{
   readonly Func<string> _answer = answer;
   public IReadOnlyList<FileMove> Moves { get; } = moves;

   public string Answer() => _answer();
}
