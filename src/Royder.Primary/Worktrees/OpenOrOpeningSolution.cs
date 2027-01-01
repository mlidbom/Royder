namespace Royder.Primary.Worktrees;

/// <summary>
///   The solution of a worktree that the private Rider has open, or is opening: the one solution it serves the worktree
///   with, which the worktree's calls go to.
/// </summary>
/// <remarks>
///   The private Rider serves a worktree one solution at a time, and a call for another doesn't switch it: a main
///   checkout whose aigents name different solutions, such as Compze's twenty, would have them opened one after the
///   other again and again. Until 2026-12-10 a call for another solution closed the one open while Rider hadn't made it
///   ready, and was otherwise refused once it was, saying only which solution the worktree served.
/// </remarks>
sealed record OpenOrOpeningSolution(string Path, bool Opening)
{
   /// <summary>Whether its file no longer exists, as after the worktree merged a branch that renamed it.</summary>
   public bool FileIsGone => !File.Exists(Path);

   /// <summary>The refusal of a call for <paramref name="another"/> solution of the worktree, saying what to do instead.</summary>
   /// <remarks>
   ///   It never says to pass a solution whose file is gone, which is refused in turn (<see cref="RegisteredWorktree.SolutionFor"/>).
   ///   The maintenance closes such a solution by itself (<see cref="ManagedWorktree.NeedsReopening"/>), unless it is still opening.
   /// </remarks>
   public InvalidOperationException RefusalOf(string another)
   {
      var whatItServes = $"This worktree {(Opening ? "is opening" : "serves")} '{Path}' in Royder's private Rider";
      var closeItFirst = $"call close_worktree with solutionPath '{Path}' first";
      return new InvalidOperationException(
         !FileIsGone ? $"{whatItServes}, which serves one solution of a worktree at a time. Pass '{Path}' as solutionName, or {closeItFirst} to open '{another}'."
         : Opening ? $"{whatItServes}, but that file no longer exists. To open '{another}', {closeItFirst}."
         : $"{whatItServes}, but that file no longer exists. Royder closes it by itself once no call uses it: "
         + $"send the call for '{another}' again in a few seconds. If it is still refused after a minute, {closeItFirst}.");
   }
}
