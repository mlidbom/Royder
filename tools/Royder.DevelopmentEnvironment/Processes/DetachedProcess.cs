using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Vanara.PInvoke;

namespace DotNetAnalysisAndRefactoringMcp.DevelopmentEnvironment.Processes;

/// <summary>
///   A program started to outlive the development tools' process that starts it, such as the keeper of a
///   <see cref="Riders.SandboxExperiment"/>: with none of that process's handles, and no console window.
/// </summary>
public static class DetachedProcess
{
   /// <summary>
   ///   Starts <paramref name="program"/> with <paramref name="arguments"/> and this process's environment: in
   ///   <paramref name="workingFolder"/>, or this process's own when it is null.
   /// </summary>
   /// <remarks>
   ///   <para>
   ///     None of its handles: a pipe that the development tools' output goes into would stay open as long as the program
   ///     ran. An agent's shell reads such a pipe, and waits until it closes.
   ///   </para>
   ///   <para>
   ///     No console window: a console program gets a console of its own, with no window, which neither shows nor closes
   ///     with the console of the process that started it.
   ///   </para>
   ///   <para>
   ///     Through <c>CreateProcess</c>: <see cref="ProcessStartInfo"/> hands a program every handle that may be inherited.
   ///   </para>
   /// </remarks>
   public static Process Start(string program, IEnumerable<string> arguments, string? workingFolder = null)
   {
      var startup = new Kernel32.STARTUPINFO { cb = (uint)Marshal.SizeOf<Kernel32.STARTUPINFO>() };
      var commandLine = new StringBuilder(CommandLine.Of(program, arguments));
      if(!Kernel32.CreateProcess(null, commandLine, null, null, bInheritHandles: false, Kernel32.CREATE_PROCESS.CREATE_NO_WINDOW, null, workingFolder, startup, out var started))
         throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not start {commandLine}.");
      using(started)
         return Process.GetProcessById((int)started.dwProcessId);
   }
}
