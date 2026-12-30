namespace AgentsToolkit.Core.Services.Launch.Terminals;

/// <summary>Which terminal emulator to use on Linux and how it takes a command line.</summary>
public static class LinuxTerminals
{
    public const string Fallback = "xterm";

    /// <summary>xdg-terminal-exec (the freedesktop default-terminal launcher) first, then $TERMINAL, then common ones.</summary>
    public static readonly IReadOnlyList<string> Preferred =
    [
        "xdg-terminal-exec", "alacritty", "kitty", "ghostty", "foot", "wezterm", "ptyxis", "gnome-terminal", "kgx",
        "konsole",
        "xfce4-terminal", "tilix", "xterm"
    ];

    /// <param name="configured">The terminal set in the settings (Launch → Terminal), if any.</param>
    /// <param name="terminalVariable">$TERMINAL.</param>
    /// <param name="isOnPath">Tells whether a program name resolves on PATH.</param>
    public static string Resolve(string? configured, string? terminalVariable, Func<string, bool> isOnPath)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return configured.Trim();

        if (isOnPath(Preferred[0])) return Preferred[0];

        if (!string.IsNullOrWhiteSpace(terminalVariable) && isOnPath(terminalVariable.Trim()))
            return terminalVariable.Trim();

        return Preferred.Skip(1).FirstOrDefault(isOnPath) ?? Fallback;
    }

    /// <summary>The arguments that come before the command: "--" for GNOME-style terminals, "-e" for the classic ones.</summary>
    public static IReadOnlyList<string> CommandPrefix(string terminal)
    {
        return Path.GetFileName(terminal) switch
        {
            "xdg-terminal-exec" or "kitty" or "foot" => [],
            "gnome-terminal" or "kgx" or "ptyxis" or "tilix" => ["--"],
            "wezterm" => ["start", "--"],
            "xfce4-terminal" => ["-x"],
            _ => ["-e"]
        };
    }

    /// <summary>The terminal of Launch › Terminal on this machine: <paramref name="configured" />, else $TERMINAL and PATH as <see cref="Resolve" /> reads them.</summary>
    public static string Current(string? configured)
    {
        return Resolve(configured, Environment.GetEnvironmentVariable("TERMINAL"),
            program => IsOnPath(program, Environment.GetEnvironmentVariable("PATH")));
    }

    public static bool IsOnPath(string program, string? pathVariable)
    {
        if (program.StartsWith('/')) return File.Exists(program);

        return (pathVariable ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Any(directory => File.Exists(Path.Combine(directory, program)));
    }
}