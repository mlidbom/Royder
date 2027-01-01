using Compze.Must;
using Compze.xUnitBDD;
using Royder.DevelopmentEnvironment.Plugin;
using static Compze.Must.MustActions;

// ReSharper disable InconsistentNaming

namespace Royder.Specifications.Installation;

/// <summary>
///   A plugins folder of a Rider with a build from before 2027-01-01, in the folder the plugin had then and with the names its
///   files had. No Rider runs with it.
/// </summary>
public class When_a_build_is_in_the_folder_the_plugin_had_until_2027 : IDisposable
{
   const string OldFolder = "DotNetAnalysisAndRefactoringMcp";
   static readonly string[] FilesOfTheOldBuild = [@"dotnet\DotNetAnalysisAndRefactoringMcp.dll", @"lib\DotNetAnalysisAndRefactoringMcp-0.15.1.jar"];

   readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("royder-installation-");
   readonly PluginBuild _build;
   readonly InstalledPlugin _plugin;

   public When_a_build_is_in_the_folder_the_plugin_had_until_2027(TheSandboxWithTheFixtureSolution sandbox)
   {
      _build = sandbox.Build;
      _plugin = new InstalledPlugin(PluginsFolder, Path.Combine(_folder.FullName, "replaced-builds"));
      WriteAnOldBuild();
   }

   public void Dispose() => _folder.Delete(recursive: true);

   string PluginsFolder => Path.Combine(_folder.FullName, "plugins");

   IReadOnlyList<string> FoldersOfPlugins => [.. Directory.GetDirectories(PluginsFolder).Select(it => Path.GetFileName(it))];

   IReadOnlyList<string> FilesInTheFolderRoyder =>
      [.. Directory.GetFiles(Path.Combine(PluginsFolder, "Royder"), "*", SearchOption.AllDirectories).Select(it => Path.GetRelativePath(Path.Combine(PluginsFolder, "Royder"), it)).Order(StringComparer.Ordinal)];

   void WriteAnOldBuild()
   {
      foreach(var file in FilesOfTheOldBuild)
      {
         var path = Path.Combine(PluginsFolder, OldFolder, file);
         Directory.CreateDirectory(Path.GetDirectoryName(path)!);
         File.WriteAllText(path, "old");
      }
   }

   public class and_a_build_is_installed_while_a_process_has_that_folder_open : When_a_build_is_in_the_folder_the_plugin_had_until_2027
   {
      readonly Exception _thrown;

      public and_a_build_is_installed_while_a_process_has_that_folder_open(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox)
      {
         var before = Environment.CurrentDirectory;
         Environment.CurrentDirectory = Path.Combine(PluginsFolder, OldFolder); // A process has its current folder open.
         try { _thrown = Invoking(() => _plugin.Install(_build)).Must().Throw<IOException>().Which; }
         finally { Environment.CurrentDirectory = before; }
      }

      [XF] public void the_exception_names_the_folder() => _thrown.Message.Must().Contain(OldFolder);
      [XF] public void that_build_is_the_installed_one_nevertheless() => _plugin.Must().Satisfy(it => it.HasThePluginOf(_build));
      [XF] public void the_next_install_deletes_the_folder()
      {
         _plugin.Install(_build);
         FoldersOfPlugins.Must().SequenceEqual(["Royder"]);
      }
   }

   public class and_a_build_is_installed : When_a_build_is_in_the_folder_the_plugin_had_until_2027
   {
      public and_a_build_is_installed(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox) => _plugin.Install(_build);

      [XF] public void only_the_folder_Royder_is_left() => FoldersOfPlugins.Must().SequenceEqual(["Royder"]);
      [XF] public void that_build_is_the_installed_one() => _plugin.Must().Satisfy(it => it.HasThePluginOf(_build));

      public class and_the_build_it_replaced_is_put_back : and_a_build_is_installed
      {
         public and_the_build_it_replaced_is_put_back(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox) => _plugin.PutBackTheBuildItReplaced();

         [XF] public void only_the_folder_Royder_is_left_then_too() => FoldersOfPlugins.Must().SequenceEqual(["Royder"]);
         [XF] public void the_folder_Royder_has_the_files_of_the_old_build_alone() => FilesInTheFolderRoyder.Must().SequenceEqual(FilesOfTheOldBuild);
         [XF] public void a_build_counts_as_installed() => _plugin.Must().Satisfy(it => it.IsInstalled);
      }

      public class and_then_an_old_checkout_installs_its_own_beside_it : and_a_build_is_installed
      {
         public and_then_an_old_checkout_installs_its_own_beside_it(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox) => WriteAnOldBuild();

         [XF] public void the_build_has_to_be_installed_again() => _plugin.Must().Satisfy(it => !it.HasThePluginOf(_build));

         public class and_the_build_is_installed_again : and_then_an_old_checkout_installs_its_own_beside_it
         {
            public and_the_build_is_installed_again(TheSandboxWithTheFixtureSolution sandbox) : base(sandbox) => _plugin.Install(_build);

            [XF] public void only_the_folder_Royder_is_left_again() => FoldersOfPlugins.Must().SequenceEqual(["Royder"]);
            [XF] public void the_build_is_the_installed_one() => _plugin.Must().Satisfy(it => it.HasThePluginOf(_build));
         }
      }
   }
}
