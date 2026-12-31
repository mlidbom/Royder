using System.Diagnostics;
using System.Globalization;
using DotNetAnalysisAndRefactoringMcp.DevelopmentEnvironment.Desktops;
using Hesks;

namespace DotNetAnalysisAndRefactoringMcp.DevelopmentEnvironment.Riders;

/// <summary>
///   The running frontend process of a <see cref="SandboxRider"/>, which owns its windows, and the hesk it runs on. Its
///   start stores both in a file, by which the commands after it find them.
/// </summary>
sealed class SandboxProcess
{
   readonly Process _process;

   SandboxProcess(Process process, string heskName)
   {
      _process = process;
      HeskName = heskName;
   }

   public int Id => _process.Id;

   /// <summary>The <see cref="IHesk.Name"/> of the hesk it runs on.</summary>
   public string HeskName { get; }

   /// <summary>Stores <paramref name="process"/> and the <paramref name="hesk"/> it was started on in <paramref name="file"/>.</summary>
   public static void Store(string file, Process process, IHesk hesk) =>
      File.WriteAllText(file, string.Create(CultureInfo.InvariantCulture, $"{process.Id};{process.StartTime.Ticks};{hesk.Name}"));

   /// <summary>The process stored in <paramref name="file"/>, or null if none is, or it has exited.</summary>
   public static SandboxProcess? FindRunning(string file)
   {
      if(!File.Exists(file)) return null;
      var stored = File.ReadAllText(file).Split(';');
      var process = Process.GetProcesses().FirstOrDefault(it => it.Id == int.Parse(stored[0], CultureInfo.InvariantCulture));
      return process is not null && process.StartTime.Ticks == long.Parse(stored[1], CultureInfo.InvariantCulture) ? new SandboxProcess(process, stored[2]) : null;
   }

   /// <summary>Opens the hesk it runs on, or returns null if it has exited.</summary>
   /// <remarks>
   ///   Once it has exited, the hesk of that name can be another borrower's. It still running after the hesk was opened
   ///   shows that the opened one is its own, and stays so: an opened <see cref="IHesk"/> never reaches a later
   ///   borrower's programs.
   /// </remarks>
   /// <exception cref="HeskNotBorrowedException">It runs, but the process that held its hesk open was ended.</exception>
   public IHesk? OpenHeskUnlessExited()
   {
      IHesk? hesk = null;
      try
      {
         hesk = IHesk.Open(HeskName);
         if(_process.HasExited) return null;
         var opened = hesk;
         hesk = null;
         return opened;
      }
      catch(HeskNotBorrowedException) when(_process.HasExited) { return null; }
      finally { hesk?.Dispose(); }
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
