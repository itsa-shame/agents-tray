namespace AgentsTray.Emulators.Claude;

/// <summary>
///     <c>claude install</c>, which the native installer script runs on the binary it downloaded: the binary keeps itself
///     as <c>~/.local/share/claude/versions/&lt;version&gt;</c> and puts the launcher at <c>~/.local/bin/claude</c> — a copy
///     on Windows, a link into the versions folder elsewhere.
/// </summary>
public static class ClaudeInstaller
{
    public static int Run(string home, string version)
    {
        var source = Environment.ProcessPath ?? throw new InvalidOperationException("No executable path.");
        var versions = Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data &&
                                    Path.IsPathFullyQualified(data)
            ? data
            : Path.Combine(home, ".local", "share"), "claude", "versions");
        var bin = Path.Combine(home, ".local", "bin");
        Directory.CreateDirectory(versions);
        Directory.CreateDirectory(bin);

        var kept = Path.Combine(versions, version);
        File.Copy(source, kept, true);
        File.WriteAllText(kept + ".version", version);
        var launcher = Path.Combine(bin, OperatingSystem.IsWindows() ? "claude.exe" : "claude");
        if (OperatingSystem.IsWindows())
        {
            File.Copy(source, launcher, true);
        }
        else
        {
            if (File.Exists(launcher) || Directory.Exists(launcher)) File.Delete(launcher);
            File.CreateSymbolicLink(launcher, kept);
            File.SetUnixFileMode(kept, (UnixFileMode)0b111_101_101);
        }

        File.WriteAllText(launcher + ".version", version);
        Console.WriteLine($"✔ Claude Code successfully installed!  Version: {version}  Location: {launcher}");
        return 0;
    }
}
