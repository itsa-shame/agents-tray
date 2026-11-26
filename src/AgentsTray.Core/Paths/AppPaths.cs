using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Paths;

/// <summary>The app's own state: settings, subscriptions, status-line records, logs.</summary>
public sealed record AppPaths(string DataDir)
{
    public const string FolderName = "AgentsTray";

    public string StatusDir => Path.Combine(DataDir, "status");

    public string LaunchDir => Path.Combine(DataDir, "launches");

    /// <summary>Antigravity status-line records, one per conversation.</summary>
    public string AntigravityDir => Path.Combine(DataDir, "antigravity");

    public string ConfigFile => Path.Combine(DataDir, "config.json");

    public string AccountsFile => Path.Combine(DataDir, "accounts.json");

    public string LogDir => Path.Combine(DataDir, "logs");

    /// <summary>The single-instance lock and the socket a second start talks to the running app through.</summary>
    public string InstanceDir => Path.Combine(DataDir, "instance");

    /// <summary>Where the macOS installer puts the CLI (the app itself is a separate .app bundle).</summary>
    public string BinDir => Path.Combine(DataDir, "bin");

    /// <summary>
    /// Windows: %LOCALAPPDATA%\AgentsTray. macOS: ~/Library/Application Support/AgentsTray (spelled out,
    /// because a Catalyst app and a plain macOS CLI disagree on special folders). Linux:
    /// $XDG_DATA_HOME/AgentsTray, else ~/.local/share/AgentsTray.
    /// </summary>
    public static AppPaths For(HostOs os, string home, string? localAppData, string? xdgDataHome) => os switch
    {
        HostOs.Windows => new(Path.Combine(localAppData ?? Path.Combine(home, "AppData", "Local"), FolderName)),
        HostOs.MacOS => new(Path.Combine(home, "Library", "Application Support", FolderName)),
        _ => new(Path.Combine(
            !string.IsNullOrWhiteSpace(xdgDataHome) && Path.IsPathRooted(xdgDataHome) ? xdgDataHome : Path.Combine(home, ".local", "share"),
            FolderName)),
    };

    public static AppPaths Default() => For(
        Host.Current,
        Host.HomeDirectory(),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetEnvironmentVariable("XDG_DATA_HOME"));
}
