using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Util;
using JetBrains.Util.Logging;
using Royder.Swapping;

namespace Royder.Installation;

/// <summary>
///   The folder that the plugin had in Rider's plugins folder up to version 0.15.1, <c>DotNetAnalysisAndRefactoringMcp</c>.
///   An automatic update to a later version leaves it there, beside <c>Royder</c>.
/// </summary>
/// <remarks>
///   Tried with Rider 2026.3.1 on 2027-01-01. Rider loads only the newer version of the two. But uninstalling Royder deletes
///   only the folder <c>Royder</c>, and the next start loads version 0.15.1 again. Rider's automatic update,
///   <c>PluginAutoUpdater</c>, deletes only a folder of the same name as the one in the new version's zip. Its button Update
///   and its Install Plugin from Disk delete the folder of the installed version.
/// </remarks>
//todo: Remove this, with its specification, once hardly anybody updates from 0.15.1 or older: when the Marketplace shows next to
// no downloads of those versions for some months. They were downloaded 70 times in all by 2027-01-01.
static class OldPluginFolder
{
   const string Name = "DotNetAnalysisAndRefactoringMcp";
   const string NameOfThePluginsFolderNow = "Royder";

   /// <summary>The folder of the old host, in the plugin's folder.</summary>
   const string HostFolder = "dotnet";

   const string Host = "DotNetAnalysisAndRefactoringMcp.dll";

   static readonly ILogger Log = Logger.GetLogger(typeof(OldPluginFolder));

   /// <summary>Starts to delete it on a thread of the pool, if it is there. If that fails, the next tools build tries again.</summary>
   public static void StartDeleting() => Task.Run(DeleteIfLeftBehind);

   static void DeleteIfLeftBehind()
   {
      try
      {
         if(Find() is {} folder) Delete(folder);
      }
      catch(Exception exception) when(exception is IOException or UnauthorizedAccessException)
      {
         Log.Warn($"Royder: the plugin's old folder wasn't deleted. The next tools build tries again. {exception}");
      }
   }

   /// <summary>
   ///   The folder, if it is beside the folder that this plugin runs from, and has the old host in it: nothing else tells that it is
   ///   ours. Not if it is a junction or another link, whose files are elsewhere.
   /// </summary>
   static DirectoryInfo Find()
   {
      var plugin = new FileInfo(typeof(SwappableTools).Assembly.Location).Directory?.Parent;
      if(plugin is not { Name: NameOfThePluginsFolderNow, Parent: {} plugins }) return null;

      var folder = new DirectoryInfo(Path.Combine(plugins.FullName, Name));
      var isOurs = folder.Exists && !folder.Attributes.HasFlag(FileAttributes.ReparsePoint) && File.Exists(Path.Combine(folder.FullName, HostFolder, Host));
      return isOurs ? folder : null;
   }

   /// <remarks>
   ///   The old host is deleted last: if a deletion fails partway, <see cref="Find"/> still finds the folder the next time. A link
   ///   in the folder is deleted itself, not what it leads to.
   /// </remarks>
   static void Delete(DirectoryInfo folder)
   {
      foreach(var subfolder in folder.GetDirectories().Where(it => it.Name != HostFolder)) subfolder.Delete(recursive: true);
      folder.Delete(recursive: true);
      Log.Info($"Royder: deleted {folder.FullName}, the folder of the version that this one replaced.");
   }
}
