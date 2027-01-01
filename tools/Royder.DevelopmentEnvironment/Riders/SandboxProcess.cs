using System.Diagnostics;
using System.Globalization;
using DotNetAnalysisAndRefactoringMcp.DevelopmentEnvironment.Desktops;
using Hesks;

namespace DotNetAnalysisAndRefactoringMcp.DevelopmentEnvironment.Riders;

/// <summary>
///   The running frontend process of a <see cref="SandboxRider"/>, which owns its windows and runs on a hesk. Its start
///   stores it in a file, by which the commands after it find it.
/// </summary>
sealed class SandboxProcess
{
   readonly Process _process;

   SandboxProcess(Process process) => _process = process;

   public int Id => _process.Id;

   /// <summary>Stores <paramref name="process"/> in <paramref name="file"/>.</summary>
   public static void Store(string file, Process process) =>
      File.WriteAllText(file, string.Create(CultureInfo.InvariantCulture, $"{process.Id};{process.StartTime.Ticks}"));

   /// <summary>The process stored in <paramref name="file"/>, or null if none is, or it has exited.</summary>
   public static SandboxProcess? FindRunning(string file)
   {
      if(!File.Exists(file)) return null;
      var stored = File.ReadAllText(file).Split(';');
      var process = Process.GetProcesses().FirstOrDefault(it => it.Id == int.Parse(stored[0], CultureInfo.InvariantCulture));
      return process is not null && process.StartTime.Ticks == long.Parse(stored[1], CultureInfo.InvariantCulture) ? new SandboxProcess(process) : null;
   }

   /// <summary>Opens the hesk it runs on, or returns null if it has exited.</summary>
   /// <exception cref="HeskNotBorrowedException">It runs, but the process that held its hesk open was ended.</exception>
   public IHesk? OpenHeskUnlessExited()
   {
      try { return IHesk.Open(_process); }
      catch(HeskNotBorrowedException) when(_process.HasExited) { return null; }
   }

   /// <summary>Its windows apart from its splash screen, on the calling thread's desktop: call it in <see cref="IHesk.Run{T}"/>.</summary>
   public IReadOnlyList<TopLevelWindow> Frames() =>
      [.. TopLevelWindow.AllVisible().Where(it => it.ProcessId == Id && it.Title.Length > 0 && it.Title != "splash")];

   /// <summary>
   ///   Asks its windows on <paramref name="hesk"/> to close, again every 5 seconds, until it exits, and returns whether
   ///   it did within <paramref name="timeout"/>.
   /// </summary>
   public bool CloseWindowsUntilExited(IHesk hesk, TimeSpan timeout)
   {
      var closing = Stopwatch.StartNew();
      while(closing.Elapsed < timeout)
      {
         if(_process.HasExited) return true;
         hesk.Run(() =>
         {
            foreach(var window in Frames()) window.AskToClose();
         });
         if(_process.WaitForExit(TimeSpan.FromSeconds(5))) return true;
      }

      return _process.HasExited;
   }

   /// <summary>Ends it and the processes it started, and returns whether it exited within <paramref name="timeout"/>.</summary>
   public bool Kill(TimeSpan timeout)
   {
      _process.Kill(entireProcessTree: true);
      return _process.WaitForExit(timeout);
   }
}
