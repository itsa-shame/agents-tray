using AgentsTray.Core.Services.Agents.Abstractions;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Installations.Abstractions;
using AgentsTray.Core.Services.Sessions.Abstractions;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.StatusLine.Abstractions;
using AgentsTray.Core.Services.Memory.Abstractions;
using AgentsTray.Core.Services.Memory.Import.Antigravity;
using AgentsTray.Core.Services.Memory.Connection.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Agents.Antigravity;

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