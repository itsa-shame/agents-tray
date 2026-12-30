using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Connection.Claude;
using AgentsToolkit.Core.Services.Memory.Import.Claude;
using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.Subscriptions.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Claude;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary>Claude Code.</summary>
public sealed class ClaudeAgent(ClaudePaths paths, AgentMachine machine) : AgentBase(machine)
{
    public override AgentKind Kind => AgentKind.Claude;

    public ClaudePaths Paths => paths;

    public override IAgentInstallation Installation { get; } = new ClaudeInstallation();

    public override IAgentStatusLine? StatusLine { get; } = new ClaudeStatusLine(paths);

    public override IAgentSubscriptions Subscriptions { get; } = new ClaudeSubscriptions(paths);

    public override IMemoryConnection Memory { get; } = new ClaudeMemoryConnection(paths);

    public override IAgentMemorySource OwnMemory { get; } = new ClaudeMemorySource();

    public override IReadOnlyList<IPortableStore> Portable { get; } = ClaudePortable.Stores(paths);

    /// <summary>Folds from a few lines on; "paste again to expand".</summary>
    public override PromptInput PromptInput { get; } = new(true);

    public override IAgentHeadless Headless { get; } = new ClaudeHeadless();

    public override IToolsConnection Tools { get; } = new JsonToolsConnection(
        ClaudeSubscriptions.Skills.RelativePath, paths.GlobalConfigFileOf, entry => entry["type"] = "stdio");

    /// <summary>The native installer ships an .exe; no npm shim is looked for.</summary>
    protected override IReadOnlyList<string> ExecutableNames => [OnWindows ? "claude.exe" : "claude"];

    /// <summary>Always: its main subscription is the one Claude Code itself is signed in with.</summary>
    public override bool IsSignedIn()
    {
        return true;
    }

    public override IAgentSessions CreateSessions(SessionSources sources)
    {
        return new ClaudeSessions(paths, sources);
    }

    /// <summary>
    ///     The native installer's ~/.local/bin first; on macOS and Linux also the old local install and the package
    ///     managers' folders, all before PATH.
    /// </summary>
    protected override IEnumerable<string> WellKnownFiles()
    {
        var name = ExecutableNames[0];
        yield return Path.Combine(Machine.Folders.Home, ".local", "bin", name);
        if (OnWindows) yield break;

        yield return Path.Combine(Machine.Folders.Home, ".claude", "local", name);
        foreach (var folder in UnixBinFolders) yield return Path.Combine(folder, name);
    }

    /// <summary>Nothing after PATH: the package managers' folders came first.</summary>
    protected override IEnumerable<string> SearchFolders()
    {
        return [];
    }
}