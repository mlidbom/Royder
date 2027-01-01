using Compze.Must;
using Compze.SystemBX;
using Compze.xUnitBDD;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Refactoring;

/// <summary>A type that 25 files beside its own use. A rename that changed 382 files answered 25,000 characters (2026-12-03).</summary>
public class When_a_rename_changes_more_files_than_it_lists(TheSandboxWithTheFixtureSolution sandbox)
{
   static readonly RunOnce<Observed> Once = new();
   readonly Observed _the = Once.Result(() => Rename(sandbox));

   [XF] public void it_lists_20_and_says_how_many_more_there_are_and_what_shows_them_all() =>
      _the.Answer.Must().Satisfy(it => it.ContainsOrdinal("Changed 26 files:\n") && FilesIn(it) == 20 && it.ContainsOrdinal("\n  and 6 more: git status shows them all"));

   [XF] public void the_renamed_file_is_the_first() => _the.Answer.Must().Contain("Changed 26 files:\n  Shapes.Drawing\\Crowding\\Throng.cs, renamed from Crowd.cs\n");

   [XF] public void it_changes_those_it_does_not_list_too() => _the.FilesWithTheNewName.Must().Be(26);

   [XF] public void a_preview_lists_as_many_and_names_no_command_for_the_rest() =>
      _the.Preview.Must().Satisfy(it => it.ContainsOrdinal("Would change 26 files:\n") && FilesIn(it) == 20 && it.EndsWithOrdinal("\n  and 6 more"));

   sealed record Observed(string Preview, string Answer, int FilesWithTheNewName);

   static int FilesIn(string answer) => answer.Split('\n').Count(it => it.StartsWithOrdinal("  Shapes.Drawing\\Crowding\\"));

   static Observed Rename(TheSandboxWithTheFixtureSolution sandbox)
   {
      var folder = sandbox.PathOf("Shapes.Drawing/Crowding");
      try
      {
         sandbox.McpServer.ChangeOnDiskAndWaitForTheFileWatcher(() =>
         {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "Crowd.cs"), "namespace Shapes.Drawing.Crowding;\n\npublic sealed class Crowd;\n");
            foreach(var number in Enumerable.Range(1, 25))
               File.WriteAllText(Path.Combine(folder, $"Member{number}.cs"), $"namespace Shapes.Drawing.Crowding;\n\npublic sealed record Member{number}(Crowd Crowd);\n");
         });
         WaitUntilRiderHasTakenThemIn();
         var preview = Call(dryRun: true);
         var answer = Call(dryRun: false);
         return new Observed(preview, answer, Directory.GetFiles(folder).Count(it => File.ReadAllText(it).ContainsOrdinal("Throng")));
      }
      finally
      {
         Directory.Delete(folder, recursive: true);
         WaitUntilRiderHasTakenThemIn();
      }

      void WaitUntilRiderHasTakenThemIn() => sandbox.McpServer.WaitUntilRiderHasTakenInTheChangesOnDisk(sandbox.PathOf("Shapes/Circle.cs"), TimeSpan.FromMinutes(1));

      string Call(bool dryRun) => sandbox.McpServer.CallTool("rename_symbol", new { symbolName = "Shapes.Drawing.Crowding.Crowd", newName = "Throng", dryRun });
   }
}
