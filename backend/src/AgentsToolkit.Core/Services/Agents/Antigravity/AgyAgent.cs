using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Connection.Antigravity;
using AgentsToolkit.Core.Services.Memory.Import.Antigravity;
using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.Subscriptions.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Antigravity;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>Google Antigravity CLI (agy).</summary>
public sealed class AgyAgent(AntigravityPaths paths, AgentMachine machine) : AgentBase(machine)
{
    public override AgentKind Kind => AgentKind.Antigravity;

    public AntigravityPaths Paths => paths;

    public override IAgentInstallation Installation { get; } = new AgyInstallation();

    public override IAgentStatusLine? StatusLine { get; } = new AgyStatusLine(paths);

    public override IAgentSubscriptions Subscriptions { get; } = new AgySubscriptions(paths);

    public override IMemoryConnection Memory { get; } = new AgyMemoryConnection();

    public override IAgentMemorySource OwnMemory { get; } = new AgyMemorySource();

    public override IReadOnlyList<IPortableStore> Portable { get; } = AgyPortable.Stores();

    /// <summary>Shows 800 characters and 12 lines; folds 1010 characters or 20 lines (1.6.5).</summary>
    public override PromptInput PromptInput { get; } = new(false, 800, 12);

    public override IAgentHeadless Headless { get; } = new AgyHeadless();

    public override IToolsConnection Tools { get; } = new JsonToolsConnection(AgyPortable.SkillsFolder,
        folder => Path.Combine(folder, "config", "mcp_config.json"),
        entry => entry["timeout"] = (int)ToolsServer.ToolTime.TotalMilliseconds);

    /// <summary>Once its CLI has worked here signed in (<see cref="AntigravityPaths.SignedInTraces" />).</summary>
    public override bool IsSignedIn()
    {
        return paths.SignedInTraces.Any(path => File.Exists(path) || Directory.Exists(path));
    }

    public override IAgentSessions CreateSessions(SessionSources sources)
    {
        return new AgySessions(paths, sources);
    }

    /// <summary>The installer's agy.exe and WinGet's link on Windows; ~/.local/bin elsewhere.</summary>
    protected override IEnumerable<string> WellKnownFiles()
    {
        if (!OnWindows)
        {
            yield return Path.Combine(Machine.Folders.Home, ".local", "bin", CommandName);
            yield break;
        }

        if (Machine.Folders.LocalAppData is not { Length: > 0 } local) yield break;

        yield return Path.Combine(local, "agy", "bin", "agy.exe");
        yield return Path.Combine(local, "Microsoft", "WinGet", "Links", "agy.exe");
    }
}