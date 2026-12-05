namespace AgentsTray.Sandbox.Agents.Agy;

/// <summary>
///     <c>agy install</c>, which the install script runs on the build it staged: the build puts itself at
///     <c>%LOCALAPPDATA%\agy\bin\agy.exe</c> on Windows and <c>~/.local/bin/agy</c> elsewhere (<c>--dir</c> picks another
///     folder). The build carries its version (<see cref="EmulatorVersion" />).
/// </summary>
public static class AgyInstaller
{
    public static int Run(string home, string version, string? folder)
    {
        var source = Environment.ProcessPath ?? throw new InvalidOperationException("No executable path.");
        var target = folder ?? (OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Path.Combine(home, "AppData", "Local"),
                "agy", "bin")
            : Path.Combine(home, ".local", "bin"));
        ExecutableFile.Replace(source, Path.Combine(target, OperatingSystem.IsWindows() ? "agy.exe" : "agy"));
        Console.WriteLine($"Antigravity CLI {version} installed to {target}");
        return 0;
    }
}
