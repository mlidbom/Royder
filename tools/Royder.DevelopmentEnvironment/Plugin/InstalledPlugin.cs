using System.Globalization;
using Compze.SystemBX;

namespace Royder.DevelopmentEnvironment.Plugin;

/// <summary>
///   The plugin as installed in one Rider's plugins folder: <c>Royder\dotnet</c> for the host, <c>Royder\lib</c> for the
///   frontend jar, and <c>Royder\tools</c> for the tools build it was installed with, which its host serves unless a newer
///   one is deployed elsewhere. Rider loads the host when it starts.
/// </summary>
/// <remarks>
///   A running Rider has the backend assembly open, so its files can't be overwritten or deleted. They can be moved
///   aside within the drive, though, and the running Rider keeps using the moved copy until it restarts. So installing
///   moves the current files to a folder of replaced builds and copies the new ones in, and a restart takes the new
///   build. The newest <see cref="ReplacedBuildsKept"/> replaced builds are kept, for
///   <see cref="PutBackTheBuildItReplaced"/> to restore.
/// </remarks>
public sealed class InstalledPlugin
{
   /// <summary>
   ///   How many replaced builds are kept. Every run of the specifications installs a build in the sandbox, so without
   ///   a limit they would pile up.
   /// </summary>
   const int ReplacedBuildsKept = 10;

   readonly string _pluginFolder;

   /// <summary>
   ///   The plugin's folder until 2027-01-01. A Rider must never have the plugin in both folders, so a build found here is
   ///   replaced like one in <see cref="_pluginFolder"/>, and the folder is deleted.
   /// </summary>
   /// <remarks>
   ///   todo: Remove it, with its specifications, once the everyday Riders have the plugin in <see cref="_pluginFolder"/> and
   ///   nobody installs from a checkout of before 2027-01-01. In other users' Riders, Rider deletes the folder when it updates the
   ///   plugin, or else the tools do (<c>OldPluginFolder</c>).
   /// </remarks>
   readonly string _pluginFolderBefore20270101;

   readonly string _replacedBuildsFolder;

   /// <param name="pluginsFolder">The Rider's plugins folder, which holds a folder per plugin.</param>
   /// <param name="replacedBuildsFolder">Where builds that a newer one replaced are kept, one folder each.</param>
   public InstalledPlugin(string pluginsFolder, string replacedBuildsFolder)
   {
      _pluginFolder = Path.Combine(pluginsFolder, "Royder");
      _pluginFolderBefore20270101 = Path.Combine(pluginsFolder, "DotNetAnalysisAndRefactoringMcp");
      _replacedBuildsFolder = replacedBuildsFolder;
   }

   /// <summary>The plugin's folder, in the Rider's plugins folder.</summary>
   public string Folder => _pluginFolder;

   /// <summary>Whether a build of the plugin is installed: any Rider that has its frontend jar loads the plugin.</summary>
   public bool IsInstalled => InstalledFrontendJar is not null;

   /// <summary>Replaces the installed build, if any, by <paramref name="build"/>.</summary>
   public void Install(PluginBuild build)
   {
      MoveTheInstalledBuildInto(NewReplacedBuildsFolder());
      foreach(var (subfolder, file) in build.HostFiles)
      {
         Directory.CreateDirectory(Path.Combine(_pluginFolder, subfolder));
         File.Copy(file, Path.Combine(_pluginFolder, subfolder, Path.GetFileName(file)));
      }

      new ToolsBuilds(Path.Combine(_pluginFolder, "tools")).Deploy(build);
      RecordTheInstall();
      DeleteAllButTheNewestReplacedBuilds();
      DeleteTheFolderBefore20270101();
   }

   /// <summary>
   ///   Whether the installed plugin is that of <paramref name="build"/>: its host and its frontend jar. If it is, the
   ///   build's tools can be deployed to a running Rider without installing anything, and without a restart.
   /// </summary>
   /// <remarks>
   ///   The frontend jar too: until 2026-11-17 only the host was compared, and a change to the plugin's descriptor alone
   ///   never got installed.
   /// </remarks>
   public bool HasThePluginOf(PluginBuild build) => !HasABuildInTheFolderBefore20270101 && HasTheHostOf(build) && HasTheFrontendJarOf(build);

   bool HasTheHostOf(PluginBuild build)
   {
      var installed = Path.Combine(_pluginFolder, "dotnet", "Royder.Host.dll");
      return File.Exists(installed) && PluginBuild.IdentityOf(installed) == build.HostIdentity;
   }

   bool HasTheFrontendJarOf(PluginBuild build) => InstalledFrontendJar is {} installed && FrontendJar.IdentityOf(installed) == build.FrontendIdentity;

   bool HasABuildInTheFolderBefore20270101 =>
      Directory.Exists(_pluginFolderBefore20270101) && Directory.EnumerateFiles(_pluginFolderBefore20270101, "*", SearchOption.AllDirectories).Any();

   string? InstalledFrontendJar
   {
      get
      {
         var lib = Path.Combine(_pluginFolder, "lib");
         return Directory.Exists(lib) ? Directory.GetFiles(lib, "*.jar").SingleOrDefault() : null;
      }
   }

   /// <summary>
   ///   When the installed host was installed or put back, unless that wasn't recorded. A Rider started before then
   ///   still runs the host it replaced.
   /// </summary>
   /// <remarks>
   ///   Recorded in a file of its own: the files' times don't tell. The files are moved out of their folders and the new
   ///   ones copied in, and Windows gives a file created right after one of the same name left the old one's creation
   ///   time (file-name tunneling).
   /// </remarks>
   public DateTime? HostInstalledAt =>
      File.Exists(InstalledAtFile) ? DateTime.Parse(File.ReadAllText(InstalledAtFile), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind) : null;

   string InstalledAtFile => Path.Combine(Path.GetDirectoryName(_replacedBuildsFolder)!, "host-installed-at.txt");

   void RecordTheInstall()
   {
      Directory.CreateDirectory(Path.GetDirectoryName(InstalledAtFile)!);
      File.WriteAllText(InstalledAtFile, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
   }

   void DeleteAllButTheNewestReplacedBuilds()
   {
      if(!Directory.Exists(_replacedBuildsFolder)) return;
      foreach(var old in Directory.GetDirectories(_replacedBuildsFolder).Order(StringComparer.Ordinal).SkipLast(ReplacedBuildsKept))
         Directory.Delete(old, recursive: true);
   }

   /// <summary>
   ///   Puts back the build the last <see cref="Install"/> replaced, keeping the build it takes out among the replaced
   ///   builds, marked as rolled back.
   /// </summary>
   public void PutBackTheBuildItReplaced()
   {
      var lastReplaced = Directory.GetDirectories(_replacedBuildsFolder).Where(it => !Path.GetFileName(it).ContainsOrdinal("_rolled-back")).Max()
                      ?? throw new InvalidOperationException($"No replaced build in {_replacedBuildsFolder} to put back.");
      MoveTheInstalledBuildInto(NewReplacedBuildsFolder() + "_rolled-back");
      MoveEveryFile(from: lastReplaced, to: _pluginFolder);
      Directory.Delete(lastReplaced, recursive: true);
      RecordTheInstall();
      DeleteTheFolderBefore20270101();
   }

   /// <summary>A folder for the build replaced now, named by the time, so that the newest sorts last.</summary>
   string NewReplacedBuildsFolder() => Path.Combine(_replacedBuildsFolder, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fffffff", CultureInfo.InvariantCulture));

   void MoveTheInstalledBuildInto(string folder)
   {
      if(Directory.Exists(_pluginFolder)) MoveEveryFile(from: _pluginFolder, to: folder);
      if(HasABuildInTheFolderBefore20270101) MoveEveryFile(from: _pluginFolderBefore20270101, to: folder + "_from-the-old-folder");
   }

   /// <summary>Deletes <see cref="_pluginFolderBefore20270101"/>, which <see cref="MoveTheInstalledBuildInto"/> has emptied.</summary>
   /// <remarks>
   ///   As the last step, so that the new build is in place even if another process has the folder open, which makes Windows
   ///   refuse. Rider ignores a plugin folder without files (tried in the sandbox, 2027-01-01), and the next install deletes
   ///   it. A Rider that runs the build that was in it doesn't keep it open.
   /// </remarks>
   void DeleteTheFolderBefore20270101()
   {
      if(Directory.Exists(_pluginFolderBefore20270101)) Directory.Delete(_pluginFolderBefore20270101, recursive: true);
   }

   /// <remarks>File by file, not the folder at once: a running Rider holds the backend assembly open, which lets the file
   ///   itself be moved but not the folder it's in.</remarks>
   static void MoveEveryFile(string from, string to)
   {
      Directory.CreateDirectory(to);
      foreach(var folder in Directory.GetDirectories(from, "*", SearchOption.AllDirectories))
         Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, folder)));
      foreach(var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
         File.Move(file, Path.Combine(to, Path.GetRelativePath(from, file)));
   }
}
