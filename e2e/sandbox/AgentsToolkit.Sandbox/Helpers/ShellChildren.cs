using System.Diagnostics;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>
///     A long shell command an agent runs for the person (Claude Code's <c>!</c> command): a shell with a program under
///     it, so the agent has a child and a grandchild, as <c>! ping -n 900 127.0.0.1</c> gives Claude Code on Windows.
///     Windows: PowerShell starting <c>PING</c>; elsewhere <c>/bin/sh</c> starting <c>sleep</c>. Both run until the time
///     is up or someone ends them.
/// </summary>
public static class ShellChildren
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

    /// <returns>The shell's and the program's process ids.</returns>
    public static async Task<(int Shell, int Program)> StartAsync(int seconds)
    {
        var start = Host.Current == HostOs.Windows ? PowerShell(seconds) : PosixShell(seconds);
        start.UseShellExecute = false;
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        start.CreateNoWindow = true;
        var shell = Process.Start(start) ?? throw new InvalidOperationException($"{start.FileName} did not start.");
        shell.StandardInput.Close();

        // The shell prints the program's id first; it keeps running, so only that line is read.
        var line = await shell.StandardOutput.ReadLineAsync().WaitAsync(StartTimeout);
        return int.TryParse(line?.Trim(), out var program)
            ? (shell.Id, program)
            : throw new InvalidOperationException($"{start.FileName} printed no process id: '{line}'.");
    }

    private static ProcessStartInfo PowerShell(int seconds)
    {
        var system = Environment.SystemDirectory;
        var ping = Path.Combine(system, "PING.EXE");
        var start = new ProcessStartInfo(Path.Combine(system, "WindowsPowerShell", "v1.0", "powershell.exe"));
        foreach (var arg in new[]
                 {
                     "-NoProfile", "-NonInteractive", "-Command",
                     $"$p = Start-Process -FilePath '{ping}' -ArgumentList '-n {seconds} 127.0.0.1' -WindowStyle Hidden " +
                     "-PassThru; [Console]::Out.WriteLine($p.Id); [Console]::Out.Flush(); $p.WaitForExit()"
                 })
            start.ArgumentList.Add(arg);
        return start;
    }

    private static ProcessStartInfo PosixShell(int seconds)
    {
        var start = new ProcessStartInfo("/bin/sh");
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add($"sleep {seconds} & echo $!; wait");
        return start;
    }
}
