using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>
///     Where the scanner looks: the OS, the home and app-data folders, PATH, and the roots each install method uses.
///     The defaults are the documented places; tests point every root into a temp folder.
/// </summary>
/// <param name="LocalAppData">Windows <c>%LOCALAPPDATA%</c>.</param>
/// <param name="AppData">Windows <c>%APPDATA%</c> (npm's default prefix).</param>
/// <param name="ProgramFiles">Windows <c>%ProgramFiles%</c> (machine-wide WinGet packages).</param>
public sealed record InstallEnvironment(
    HostOs Os,
    string Home,
    string? LocalAppData,
    string? AppData,
    string? ProgramFiles,
    IReadOnlyList<string> PathEntries)
{
    /// <summary><c>CODEX_HOME</c>; null = <c>~/.codex</c>.</summary>
    public string? CodexHome { get; init; }

    /// <summary><c>CODEX_INSTALL_DIR</c> (Codex's standalone link folder on macOS/Linux); null = <c>~/.local/bin</c>.</summary>
    public string? CodexInstallDir { get; init; }

    /// <summary><c>XDG_DATA_HOME</c>, where Claude's native versions live when set; null = <c>~/.local/share</c>.</summary>
    public string? XdgDataHome { get; init; }

    /// <summary>The file system root for system-wide paths (<c>/usr</c>, <c>/var/lib/dpkg</c>, <c>/opt/homebrew</c>).</summary>
    public string SystemRoot { get; init; } = "/";

    /// <summary>Homebrew prefixes; null = Apple Silicon, Intel and Linuxbrew under <see cref="SystemRoot" /> and home.</summary>
    public IReadOnlyList<string>? HomebrewPrefixes { get; init; }

    /// <summary>Where the app keeps the Antigravity CLI binaries it replaced (<c>&lt;data&gt;/versions/antigravity</c>).</summary>
    public string? AgyBackups { get; init; }

    public string CodexHomeOrDefault => CodexHome ?? Path.Combine(Home, ".codex");

    public string DataHome => XdgDataHome ?? Path.Combine(Home, ".local", "share");

    public string LocalBin => Path.Combine(Home, ".local", "bin");

    public IReadOnlyList<string> BrewPrefixes => HomebrewPrefixes ??
    [
        System("opt", "homebrew"), System("usr", "local"), System("home", "linuxbrew", ".linuxbrew"),
        Path.Combine(Home, ".linuxbrew")
    ];

    /// <summary>npm's usual global prefixes besides those on PATH: a GUI app on macOS gets a minimal PATH.</summary>
    public IReadOnlyList<string> NpmPrefixes => Os == HostOs.Windows
        ? AppData is { Length: > 0 } roaming ? [Path.Combine(roaming, "npm")] : []
        : [System("usr", "local"), System("opt", "homebrew"), System("usr"), Path.Combine(Home, ".npm-global")];

    public string System(params string[] parts)
    {
        return Path.Combine([SystemRoot, .. parts]);
    }

    /// <summary>The running process's environment.</summary>
    public static InstallEnvironment Default(string? agyBackups)
    {
        return new InstallEnvironment(
            Host.Current,
            Host.HomeDirectory(),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            SplitPath(Host.Current, Environment.GetEnvironmentVariable("PATH")))
        {
            CodexHome = FullOrNull(Environment.GetEnvironmentVariable("CODEX_HOME")),
            CodexInstallDir = FullOrNull(Environment.GetEnvironmentVariable("CODEX_INSTALL_DIR")),
            XdgDataHome = FullOrNull(Environment.GetEnvironmentVariable("XDG_DATA_HOME")),
            AgyBackups = agyBackups
        };
    }

    /// <summary>PATH's entries that are full paths, quotes trimmed, in order.</summary>
    public static IReadOnlyList<string> SplitPath(HostOs os, string? pathVariable)
    {
        return (pathVariable ?? "").Split(Host.PathListSeparator(os))
            .Select(entry => entry.Trim().Trim('"'))
            .Select(FullOrNull)
            .OfType<string>()
            .ToList();
    }

    private static string? FullOrNull(string? path)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) ? path : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}