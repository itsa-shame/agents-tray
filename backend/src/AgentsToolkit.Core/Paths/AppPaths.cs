using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Paths;

/// <summary>The app's own state: settings, subscriptions, status-line records, logs.</summary>
public sealed record AppPaths(string DataDir)
{
    public string StatusDir => Path.Combine(DataDir, "status");

    public string LaunchDir => Path.Combine(DataDir, "launches");

    /// <summary>Antigravity status-line records, one per conversation.</summary>
    public string AntigravityDir => Path.Combine(DataDir, "antigravity");

    /// <summary>The settings file of 0.8.0 and before: imported once into <see cref="DatabaseFile" />, then renamed.</summary>
    public string ConfigFile => Path.Combine(DataDir, "config.json");

    /// <summary>The subscriptions file of 0.8.0 and before: imported once into <see cref="DatabaseFile" />, then renamed.</summary>
    public string AccountsFile => Path.Combine(DataDir, "accounts.json");

    /// <summary>The encrypted SQLite database of the settings and subscriptions (AgentsToolkit.Persistence: AppDatabase).</summary>
    public string DatabaseFile => Path.Combine(DataDir, "settings.db");

    /// <summary>The key of <see cref="DatabaseFile" /> where it is kept in a file (Services/Settings/Keys).</summary>
    public string DatabaseKeyFile => Path.Combine(DataDir, "settings.key");

    /// <summary>The unencrypted database of 0.13.0 and before: turned into <see cref="DatabaseFile" /> once, then deleted.</summary>
    public string PlainDatabaseFile => Path.Combine(DataDir, "agents-tray.db");

    public string LogDir => Path.Combine(DataDir, "logs");

    /// <summary>The single-instance lock and the socket a second start talks to the running app through.</summary>
    public string InstanceDir => Path.Combine(DataDir, "instance");

    /// <summary>Where the macOS app installs the CLI it carries in its bundle, at a path that outlives app updates.</summary>
    public string BinDir => Path.Combine(DataDir, "bin");

    /// <summary>The Claude Code folders (CLAUDE_CONFIG_DIR) of the Claude subscriptions in folders of their own.</summary>
    public string ClaudeHomesDir => Path.Combine(DataDir, "claude");

    /// <summary>The Codex folders (CODEX_HOME) of the Codex subscriptions besides the main one.</summary>
    public string CodexHomesDir => Path.Combine(DataDir, "codex");

    /// <summary>
    ///     What a sync with a master replaced or removed, one folder per sync (<c>&lt;time&gt;-&lt;agent&gt;-&lt;id&gt;</c>), in
    ///     the items' own layout.
    /// </summary>
    public string SyncBackupsDir => Path.Combine(DataDir, "sync-backups");

    /// <summary>
    ///     The folders (--gemini_dir) of the Antigravity subscriptions besides the main one; not
    ///     <see cref="AntigravityDir" />, which holds status records.
    /// </summary>
    public string AntigravityHomesDir => Path.Combine(DataDir, "agy");

    /// <summary>
    ///     The versions page's own files: feeds.json (version lists, an hour), probes.json (<c>--version</c> answers),
    ///     staging.
    /// </summary>
    public string VersionsDir => Path.Combine(DataDir, "versions");

    public string VersionFeedsFile => Path.Combine(VersionsDir, "feeds.json");

    public string VersionProbesFile => Path.Combine(VersionsDir, "probes.json");

    /// <summary>Downloads in progress (Antigravity CLI builds), removed once used.</summary>
    public string VersionStagingDir => Path.Combine(VersionsDir, "staging");

    /// <summary>The Antigravity CLI binaries the app replaced, one folder per version.</summary>
    public string AgyBackupsDir => Path.Combine(VersionsDir, "antigravity");

    /// <summary>Prompts too long for an agent's input, a file each, kept a week (docs/open-session/PLAN.md).</summary>
    public string PromptsDir => Path.Combine(DataDir, "prompts");

    /// <summary>The IDE launches' files (docs/protocol/ide-helpers.md): launches/.</summary>
    public string IdeDir => Path.Combine(DataDir, "ide");

    /// <summary>
    ///     One-time passes of IDE launches: the CLI's <c>run --launch &lt;id&gt;</c> uses one up, so a terminal the IDE
    ///     restores and runs again starts nothing.
    /// </summary>
    public string IdeLaunchesDir => Path.Combine(IdeDir, "launches");

    /// <summary>
    ///     The tray's own SSH files (docs/remote-agents/PLAN.md, decision 8): the configuration every <c>ssh</c> it starts
    ///     reads (<see cref="SshConfigFile" />) and the host keys it was told to trust (<see cref="KnownHostsFile" />).
    /// </summary>
    public string SshDir => Path.Combine(DataDir, "ssh");

    public string SshConfigFile => Path.Combine(SshDir, "config");

    public string KnownHostsFile => Path.Combine(SshDir, "known_hosts");

    /// <summary>
    ///     A server-mode backend's subscription token key (mode 0600): a server has no key ring, so the key lives here
    ///     with the same protection the agents' own sign-in files have there.
    /// </summary>
    public string TokenKeyFile => Path.Combine(DataDir, "token.key");

    /// <summary>
    ///     This tray install's id (32 hex digits, written once): the owner every install record on a server names
    ///     (docs/remote-agents/PLAN.md, decision 20).
    /// </summary>
    public string InstallIdFile => Path.Combine(DataDir, "install-id");

    /// <summary>
    ///     Mutagen (docs/remote-agents/PLAN.md, decision 16), downloaded on first use: its pinned build in
    ///     <c>&lt;version&gt;/</c>, its own data folder <c>data/</c> (<c>MUTAGEN_DATA_DIRECTORY</c>: its daemon and sessions),
    ///     the download in <c>staging/</c>, and on macOS and Linux the ssh shim in <c>ssh/</c>.
    /// </summary>
    public string MutagenDir => Path.Combine(DataDir, "mutagen");

    /// <summary>
    ///     The shared memory's store (docs/shared-memory/PLAN.md, decision 1), downloaded when shared memory is first
    ///     enabled: its pinned build in <c>&lt;version&gt;/</c>, its data folder <c>data/</c> (the pages, the index, the
    ///     token), the folder it takes for the home folder <c>home/</c>, the download in <c>staging/</c>.
    /// </summary>
    public string MemoryDir => Path.Combine(DataDir, "memory");

    /// <summary>The shared toolkit's set and ledger (docs/shared-toolkit/PLAN.md, K1, K2).</summary>
    public string ToolkitDir => Path.Combine(DataDir, "toolkit");

    /// <summary>The shared toolkit's history: its records, the values they name, its head (docs/toolkit-history/PLAN.md, T1).</summary>
    public string ToolkitHistoryDir => Path.Combine(DataDir, "toolkit-history");

    /// <summary>
    ///     The folder mappings' own files: what a conflict's resolution moved aside (<c>aside/</c>), and an empty folder
    ///     every git of the history exchange takes as its hooks folder (<c>no-hooks/</c>).
    /// </summary>
    public string FoldersDir => Path.Combine(DataDir, "folders");

    public const string FolderName = "AgentsToolkit";

    /// <summary>The data folder's name until 0.13.0, when the app was Agents Tray.</summary>
    public const string OldFolderName = "AgentsTray";

    /// <summary>The Codex folder of a Codex subscription; the main one has none here (it is Codex's own folder).</summary>
    public string CodexHomeFor(string accountId)
    {
        return FolderFor(AgentKind.Codex, accountId);
    }

    /// <summary>
    ///     The folder of a subscription besides the main one, for an agent whose subscriptions are folders (
    ///     <see cref="Domain.Agents.AgentKinds.HasFolders" />).
    /// </summary>
    public string FolderFor(AgentKind agent, string accountId)
    {
        var parent = HomesDirOf(agent);
        return Ids.IsAccountId(accountId) && !AccountsState.ReservedIds.Contains(accountId)
            ? Path.Combine(parent, accountId)
            : throw new ArgumentException($"Not the id of a subscription with a folder of its own: {accountId}",
                nameof(accountId));
    }

    /// <summary>Where an agent's subscription folders live.</summary>
    public string HomesDirOf(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Claude => ClaudeHomesDir,
            AgentKind.Codex => CodexHomesDir,
            AgentKind.Antigravity => AntigravityHomesDir,
            _ => throw new ArgumentException($"{AgentKinds.DisplayName(agent)} subscriptions are not folders.",
                nameof(agent))
        };
    }

    /// <summary>
    ///     Windows: %LOCALAPPDATA%\AgentsToolkit. macOS: ~/Library/Application Support/AgentsToolkit (spelled out,
    ///     because a Catalyst app and a plain macOS CLI disagree on special folders). Linux:
    ///     $XDG_DATA_HOME/AgentsToolkit, else ~/.local/share/AgentsToolkit. An older version's folder: <see cref="In" />.
    /// </summary>
    public static AppPaths For(HostOs os, string home, string? localAppData, string? xdgDataHome)
    {
        return os switch
        {
            HostOs.Windows => In(localAppData ?? Path.Combine(home, "AppData", "Local")),
            HostOs.MacOS => In(Path.Combine(home, "Library", "Application Support")),
            _ => In(
                !string.IsNullOrWhiteSpace(xdgDataHome) && Path.IsPathRooted(xdgDataHome)
                    ? xdgDataHome
                    : Path.Combine(home, ".local", "share"))
        };
    }

    /// <summary>
    ///     The data folder in the OS's own place. One an older version made is used further under its old name: the
    ///     subscriptions' folders in it are where the agents are signed in (Claude Code keeps a login by its folder's
    ///     path), and sessions started from it go on running. The clients and the IDE plugins follow the same rule.
    /// </summary>
    private static AppPaths In(string place)
    {
        var folder = Path.Combine(place, FolderName);
        var old = Path.Combine(place, OldFolderName);
        return new AppPaths(!Directory.Exists(folder) && Directory.Exists(old) ? old : folder);
    }

    public static AppPaths Default()
    {
        return For(
            Host.Current,
            Host.HomeDirectory(),
            Machine.Current.LocalAppData,
            Environment.GetEnvironmentVariable("XDG_DATA_HOME"));
    }
}