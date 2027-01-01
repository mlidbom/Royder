using Compze.Must;
using Compze.xUnitBDD;
using Royder.DevelopmentEnvironment.Processes;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Installation;

/// <summary>
///   A folder with the name that the plugin's had up to version 0.15.1 is in the sandbox's plugins folder, where Rider's automatic
///   update to a later version leaves it, when the sandbox loads a tools build.
/// </summary>
public class When_a_tools_build_is_loaded_beside_a_folder_with_the_plugins_old_name : IDisposable
{
   const string OldName = "DotNetAnalysisAndRefactoringMcp";
   const string OldHost = @"dotnet\DotNetAnalysisAndRefactoringMcp.dll";

   /// <summary>Ample for deleting a folder of three files, which one of these specifications sees done.</summary>
   static readonly TimeSpan HowLongDeletingMayTake = TimeSpan.FromSeconds(3);

   readonly TheSandboxWithTheFixtureSolution _sandbox;
   readonly string _folder;
   readonly DirectoryInfo _elsewhere = Directory.CreateTempSubdirectory("royder-old-plugin-folder-");

   public When_a_tools_build_is_loaded_beside_a_folder_with_the_plugins_old_name(TheSandboxWithTheFixtureSolution sandbox)
   {
      _sandbox = sandbox;
      _folder = Path.Combine(sandbox.PluginsFolder, OldName);
   }

   public void Dispose()
   {
      if(Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true); // Of a junction, only the junction.
      _elsewhere.Delete(recursive: true);
   }

   static void Write(string folder, params string[] files)
   {
      foreach(var file in files.Select(it => Path.Combine(folder, it)))
      {
         Directory.CreateDirectory(Path.GetDirectoryName(file)!);
         File.WriteAllText(file, "old");
      }
   }

   void LoadAToolsBuild()
   {
      _sandbox.DeployTheToolsAgain();
      _sandbox.McpServer.CallTool("search_symbol", new { query = "Circle" });
      SpinWait.SpinUntil(() => !Directory.Exists(_folder), HowLongDeletingMayTake);
   }

   public class and_the_old_host_is_in_it : When_a_tools_build_is_loaded_beside_a_folder_with_the_plugins_old_name
   {
      public and_the_old_host_is_in_it(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox)
      {
         Write(_folder, OldHost, @"lib\DotNetAnalysisAndRefactoringMcp-0.15.1.jar", @"tools\2026-11-19_06-37-20-9340000\host.sha256");
         LoadAToolsBuild();
      }

      [XF] public void the_folder_is_deleted_and_the_plugins_own_stays() =>
         Directory.GetDirectories(_sandbox.PluginsFolder).Select(it => Path.GetFileName(it)).Must().Satisfy(it => it.Contains("Royder") && !it.Contains(OldName));
   }

   public class and_the_old_host_is_not_in_it : When_a_tools_build_is_loaded_beside_a_folder_with_the_plugins_old_name
   {
      public and_the_old_host_is_not_in_it(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox)
      {
         Write(_folder, "notes.txt");
         LoadAToolsBuild();
      }

      [XF] public void the_folder_stays_with_its_files() => Directory.GetFiles(_folder).Select(it => Path.GetFileName(it)).Must().SequenceEqual(["notes.txt"]);
   }

   public class and_it_is_a_junction_to_a_folder_with_the_old_host : When_a_tools_build_is_loaded_beside_a_folder_with_the_plugins_old_name
   {
      public and_it_is_a_junction_to_a_folder_with_the_old_host(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox)
      {
         Write(_elsewhere.FullName, OldHost);
         ExternalCommand.Run("cmd.exe", ["/c", "mklink", "/J", _folder, _elsewhere.FullName], sandbox.PluginsFolder);
         LoadAToolsBuild();
      }

      [XF] public void the_junction_still_leads_to_the_old_host() => File.Exists(Path.Combine(_folder, OldHost)).Must().BeTrue();
   }
}
