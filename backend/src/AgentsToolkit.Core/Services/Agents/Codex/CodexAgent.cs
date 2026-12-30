using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Connection.Codex;
using AgentsToolkit.Core.Services.Memory.Import.Codex;
using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.Subscriptions.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Codex;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Agents.Codex;

/// <summary>OpenAI Codex CLI.</summary>
public sealed class CodexAgent(CodexPaths paths, AgentMachine machine) : AgentBase(machine)
{
    public override AgentKind Kind => AgentKind.Codex;

    public CodexPaths Paths => paths;

    public override IAgentInstallation Installation { get; } = new CodexInstallation();

    /// <summary>Codex has no status line: its limits come from its rollouts.</summary>
    public override IAgentStatusLine? StatusLine => null;

    public override IAgentSubscriptions Subscriptions { get; } = new CodexSubscriptions(paths);

    public override IMemoryConnection Memory { get; } = new CodexMemoryConnection();

    public override IAgentMemorySource OwnMemory { get; } = new CodexMemorySource();

    public override IReadOnlyList<IPortableStore> Portable { get; } = CodexPortable.Stores();

    /// <summary>Folds above 1000 characters (0.178.0).</summary>
    public override PromptInput PromptInput { get; } = new(false, 1000);

    public override IAgentHeadless Headless { get; } = new CodexHeadless();

    public override IToolsConnection Tools { get; } = new CodexToolsConnection();

    /// <summary>Once <c>codex login</c> has written its file (the default, file credential store).</summary>
    public override bool IsSignedIn()
    {
        return File.Exists(paths.AuthFile);
    }

    /// <summary>A codex process without CODEX_HOME runs on ~/.codex, whatever the tray's own CODEX_HOME says.</summary>
    public override IAgentSessions CreateSessions(SessionSources sources)
    {
        return new CodexSessions(paths, CodexPaths.Resolve(null, Machine.Folders.Home).Home, sources);
    }

    /// <summary>The standalone installer's codex.exe on Windows; ~/.local/bin elsewhere.</summary>
    protected override IEnumerable<string> WellKnownFiles()
    {
        if (!OnWindows)
        {
            yield return Path.Combine(Machine.Folders.Home, ".local", "bin", CommandName);
            yield break;
        }

        if (Machine.Folders.LocalAppData is { Length: > 0 } local)
            yield return Path.Combine(local, "Programs", "OpenAI", "Codex", "bin", "codex.exe");
    }

    /// <summary>npm's global folder on Windows; elsewhere also npm's and Bun's global folders under home.</summary>
    protected override IEnumerable<string> SearchFolders()
    {
        if (OnWindows)
        {
            if (Machine.Folders.AppData is { Length: > 0 } roaming) yield return Path.Combine(roaming, "npm");

            yield break;
        }

        foreach (var folder in UnixBinFolders) yield return folder;

        yield return Path.Combine(Machine.Folders.Home, ".npm-global", "bin");
        yield return Path.Combine(Machine.Folders.Home, ".bun", "bin");
    }
}