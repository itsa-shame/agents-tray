using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.Subscriptions.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Agents.Abstractions;

/// <summary>
///     What the agents share: the executable search, in one order for all of them. First the files the agent's own
///     installers write (<see cref="WellKnownFiles" />), then every PATH entry, then <see cref="SearchFolders" /> (a GUI
///     app on macOS gets a minimal PATH); in each folder the names of <see cref="ExecutableNames" />, in turn.
/// </summary>
public abstract class AgentBase(AgentMachine machine) : IAgent
{
    public abstract AgentKind Kind { get; }

    public string CommandName => AgentKinds.CommandName(Kind);

    public abstract IAgentInstallation Installation { get; }

    public abstract IAgentStatusLine? StatusLine { get; }

    public abstract IAgentSubscriptions Subscriptions { get; }

    public abstract IMemoryConnection Memory { get; }

    public abstract IAgentMemorySource OwnMemory { get; }

    public abstract IReadOnlyList<IPortableStore> Portable { get; }

    public abstract PromptInput PromptInput { get; }

    public abstract IAgentHeadless Headless { get; }

    public abstract IToolsConnection Tools { get; }

    protected AgentMachine Machine => machine;

    protected bool OnWindows => machine.Os == HostOs.Windows;

    /// <summary>The file names looked for in a folder: on Windows the native .exe before an npm .cmd shim.</summary>
    protected virtual IReadOnlyList<string> ExecutableNames =>
        OnWindows ? [CommandName + ".exe", CommandName + ".cmd"] : [CommandName];

    /// <summary>Where package managers put executables on macOS and Linux, searched after PATH.</summary>
    protected IReadOnlyList<string> UnixBinFolders =>
    [
        machine.Folders.System("opt", "homebrew", "bin"), machine.Folders.System("usr", "local", "bin"),
        machine.Folders.System("usr", "bin")
    ];

    public string? FindExecutable()
    {
        return Candidates().FirstOrDefault(File.Exists);
    }

    public abstract bool IsSignedIn();

    public abstract IAgentSessions CreateSessions(SessionSources sources);

    /// <summary>Every file <see cref="FindExecutable" /> tries, in order.</summary>
    internal IEnumerable<string> Candidates()
    {
        var folders = PathEntries().Concat(SearchFolders());
        return WellKnownFiles()
            .Concat(folders.SelectMany(folder => ExecutableNames.Select(name => Path.Combine(folder, name))));
    }

    /// <summary>The files the agent's official installers write, tried before PATH.</summary>
    protected abstract IEnumerable<string> WellKnownFiles();

    /// <summary>Folders searched after PATH: on macOS and Linux the package managers' bin folders.</summary>
    protected virtual IEnumerable<string> SearchFolders()
    {
        return OnWindows ? [] : UnixBinFolders;
    }

    private IEnumerable<string> PathEntries()
    {
        return (machine.PathVariable ?? "").Split(Host.PathListSeparator(machine.Os))
            .Select(entry => entry.Trim().Trim('"'))
            .Where(IsUsable);
    }

    private static bool IsUsable(string directory)
    {
        try
        {
            return directory.Length > 0 && Path.IsPathFullyQualified(directory);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}