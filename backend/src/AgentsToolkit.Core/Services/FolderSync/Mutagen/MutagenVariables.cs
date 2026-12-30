namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     The environment the tray gives Mutagen's daemon and the history exchange's git (S4): Mutagen's own data folder,
///     the shim as its ssh, no daemon started by a command; and for the shim (the CLI on Windows) the tray's SSH
///     configuration and the system's ssh it runs.
/// </summary>
public static class MutagenVariables
{
    public const string DataDirectory = "MUTAGEN_DATA_DIRECTORY";

    /// <summary>The folder where Mutagen looks for <c>ssh</c> and <c>scp</c>, and nowhere else.</summary>
    public const string SshPath = "MUTAGEN_SSH_PATH";

    /// <summary><c>1</c>: a command fails when no daemon answers, instead of starting one with its own environment.</summary>
    public const string DisableAutostart = "MUTAGEN_DISABLE_AUTOSTART";

    /// <summary>Seconds ssh may take to connect (Mutagen passes 5 by default; the tray's configuration says 10).</summary>
    public const string ConnectTimeout = "MUTAGEN_SSH_CONNECT_TIMEOUT";

    /// <summary>The tray's SSH configuration, which the shim passes to ssh with <c>-F</c>.</summary>
    public const string SshConfig = "AGENTS_TOOLKIT_SSH_CONFIG";

    /// <summary>The system's ssh the shim runs.</summary>
    public const string RealSsh = "AGENTS_TOOLKIT_SSH";

    /// <summary>A folder holding Mutagen's archive for tests and offline use (the hash is checked all the same).</summary>
    public const string ArchivesOverride = "AGENTS_TOOLKIT_MUTAGEN_ARCHIVES";

    /// <summary>The daemon's and the commands' environment.</summary>
    public static IReadOnlyDictionary<string, string?> For(MutagenFiles files, string shimDir, string sshConfig,
        string realSsh)
    {
        return new Dictionary<string, string?>
        {
            [DataDirectory] = files.DataDir,
            [SshPath] = shimDir,
            [DisableAutostart] = "1",
            [ConnectTimeout] = "10",
            [SshConfig] = sshConfig,
            [RealSsh] = realSsh
        };
    }

    /// <summary>The exchange's git: ssh through the shim (an OpenSSH-like program), never a prompt.</summary>
    public static IReadOnlyDictionary<string, string?> ForGit(string shimSsh, string sshConfig, string realSsh)
    {
        return new Dictionary<string, string?>
        {
            ["GIT_SSH"] = shimSsh,
            ["GIT_SSH_VARIANT"] = "ssh",
            ["GIT_SSH_COMMAND"] = null,
            ["GIT_TERMINAL_PROMPT"] = "0",
            [SshConfig] = sshConfig,
            [RealSsh] = realSsh
        };
    }
}
