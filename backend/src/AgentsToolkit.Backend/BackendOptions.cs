using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Archives;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Backend;

/// <summary>
///     How a backend opens: the OS it serves, where the CLI that terminals run lives, and whether it serves made-up data
///     (a screenshot run: nothing read from the machine, nothing saved).
/// </summary>
public sealed record BackendOptions(HostOs Os, string CliPath, bool Demo = false)
{
    /// <summary>
    ///     The IDE plugins this install carries (IdeHelpers.VsCodePackage, IdeHelpers.JetBrainsPackage): plugins/ beside the
    ///     backend; in the macOS bundle Contents/Resources/plugins (the backend runs from Contents/Helpers).
    /// </summary>
    public string IdePlugins { get; init; } = DefaultIdePlugins(AppContext.BaseDirectory);

    /// <summary>The folder of the backend's lock and channel, where ssh's askpass helper asks; null = the data folder's.</summary>
    public string? InstanceDir { get; init; }

    /// <summary>The data folder; null = the user's (AppPaths.Default). Tests give a scratch folder.</summary>
    public string? DataDir { get; init; }

    /// <summary>The user's own SSH files the tray's configuration includes and trusts (tests: scratch files).</summary>
    public SshUserFiles SshUserFiles { get; init; } = SshUserFiles.Default;

    /// <summary>The folder of the user's key pairs (<c>~/.ssh</c>); null = that folder in the user's home.</summary>
    public string? SshKeyFolder { get; init; }

    /// <summary>The server part's archives (ServerArchives: <c>server/</c> beside the backend, or the folder its variable names).</summary>
    public string ServerArchives { get; init; } = Core.Services.ServerSetup.Archives.ServerArchives.DefaultFolder(AppContext.BaseDirectory);

    /// <summary>
    ///     A folder holding Mutagen's pinned archive instead of the download (tests, offline use; the hash is checked all the
    ///     same): <c>AGENTS_TOOLKIT_MUTAGEN_ARCHIVES</c> by default; null: the download.
    /// </summary>
    public string? MutagenArchives { get; init; } =
        Environment.GetEnvironmentVariable(Core.Services.FolderSync.Mutagen.MutagenVariables.ArchivesOverride) is { Length: > 0 } folder
            ? folder
            : null;

    /// <summary>
    ///     A folder holding the shared memory store's pinned archive instead of the download (tests, offline use; the hash
    ///     is checked all the same): <c>AGENTS_TOOLKIT_MEMORY_ARCHIVES</c> by default; null: the download.
    /// </summary>
    public string? MemoryArchives { get; init; } =
        Environment.GetEnvironmentVariable(Core.Services.Memory.Store.MemoryVariables.ArchivesOverride) is { Length: > 0 } folder
            ? folder
            : null;

    /// <summary>
    ///     The agents with their own folders; null: the user's (<c>~/.claude</c>, <c>~/.codex</c>, <c>~/.gemini</c>). A
    ///     test that runs a backend in its own process gives scratch folders here: the backend writes into the agents'
    ///     folders (the status line, the shared memory's entries), and a test must never reach the real ones.
    /// </summary>
    public Core.Services.Agents.IAgentsService? Agents { get; init; }

    /// <summary>
    ///     Variables set for every ssh a setup runs, and so for the askpass CLI it starts (tests: a scratch home, so that CLI
    ///     logs there); empty in the product.
    /// </summary>
    public IReadOnlyDictionary<string, string?> SetupEnvironment { get; init; } = new Dictionary<string, string?>();

    /// <summary>
    ///     What starts the terminals the backend opens (their error, or null when started); null = the system. Tests record
    ///     the command instead of opening a window.
    /// </summary>
    public Func<ProcessStartSpec, string?>? StartProcess { get; init; }

    /// <summary>The clock of the links to servers (their pauses); tests move it themselves.</summary>
    public TimeProvider Time { get; init; } = TimeProvider.System;

    public static string DefaultIdePlugins(string backendFolder)
    {
        var beside = Path.Combine(backendFolder, "plugins");
        var bundled = Path.GetFullPath(Path.Combine(backendFolder, "..", "Resources", "plugins"));
        return !Directory.Exists(beside) && Directory.Exists(bundled) ? bundled : beside;
    }
}
