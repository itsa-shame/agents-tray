using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Services.Agy;

/// <summary>
///     <c>agy install</c>, which the install script runs on the build it staged: the build puts itself at
///     <c>%LOCALAPPDATA%\agy\bin\agy.exe</c> on Windows and <c>~/.local/bin/agy</c> elsewhere (<c>--dir</c> picks another
///     folder). The build carries its version (<see cref="EmulatorVersion" />).
/// </summary>
public static class AgyInstaller
{
    /// <summary>Puts this build in place; the folder it went to.</summary>
    public static string Install(string home, string? folder)
    {
        var source = Environment.ProcessPath ?? throw new InvalidOperationException("No executable path.");
        var windows = Host.Current == HostOs.Windows;
        var target = folder ?? (windows
            ? Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Path.Combine(home, "AppData", "Local"),
                "agy", "bin")
            : Path.Combine(home, ".local", "bin"));
        ExecutableFile.Replace(source, Path.Combine(target, windows ? "agy.exe" : "agy"));
        return target;
    }
}
