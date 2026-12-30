using System.Diagnostics;

namespace AgentsToolkit.Cli.Tests;

/// <summary>
///     Links to folders as an installer leaves them: a junction on Windows (no privilege needed, unlike a symbolic link
///     there), a symbolic link elsewhere.
/// </summary>
internal static class Links
{
    public static void ToFolder(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        var info = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", link, target }) info.ArgumentList.Add(argument);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("cmd.exe did not start.");
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"mklink /J failed with {process.ExitCode}.");
    }
}
