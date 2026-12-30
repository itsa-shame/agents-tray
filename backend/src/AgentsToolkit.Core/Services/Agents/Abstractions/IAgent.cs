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
///     One coding agent the tray works with, through what sets it apart from the others: a feature asks the agent
///     instead of branching on its kind. Each agent lives in a folder of its own (Claude\, Codex\, Antigravity\) with its
///     paths and what else is particular to it; <see cref="IAgentsService" /> hands them out.
/// </summary>
public interface IAgent
{
    AgentKind Kind { get; }

    /// <summary>The command name, as the user would type it: claude, codex, agy.</summary>
    string CommandName { get; }

    /// <summary>How it is installed, where its installs are found, where its versions are listed.</summary>
    IAgentInstallation Installation { get; }

    /// <summary>Its status line: where it is set and how its input is saved; null without one (Codex).</summary>
    IAgentStatusLine? StatusLine { get; }

    /// <summary>What a new subscription's folder can start with, and filling one (none for Claude).</summary>
    IAgentSubscriptions Subscriptions { get; }

    /// <summary>What ties one of its folders to the shared memory's store (docs/shared-memory/PLAN.md).</summary>
    IMemoryConnection Memory { get; }

    /// <summary>
    ///     What it keeps as its own memory in one of its folders, read for the import into the shared memory
    ///     (docs/shared-memory/PLAN.md, stage M7).
    /// </summary>
    IAgentMemorySource OwnMemory { get; }

    /// <summary>
    ///     What its folders hold that another agent can take, a store per kind (skills, rules, MCP servers, the
    ///     instructions): docs/shared-memory/PLAN.md, T6.
    /// </summary>
    IReadOnlyList<IPortableStore> Portable { get; }

    /// <summary>How its input shows a pasted prompt: docs/open-session/PLAN.md.</summary>
    PromptInput PromptInput { get; }

    /// <summary>How it runs without a terminal.</summary>
    IAgentHeadless Headless { get; }

    /// <summary>Where the tray's own MCP server stands in one of its folders.</summary>
    IToolsConnection Tools { get; }

    /// <summary>
    ///     Its executable: the installer's own place first, then other well-known places, then PATH; null when it is
    ///     nowhere. On Windows a native .exe wins over an npm .cmd shim of the same name.
    /// </summary>
    string? FindExecutable();

    /// <summary>
    ///     Whether its CLI is signed in, told from its files alone (no token is read): until it is, "+" offers to sign in
    ///     and the settings say "Not signed in" (the main tile shows anyway while the agent is installed).
    /// </summary>
    bool IsSignedIn();

    /// <summary>Its sessions, read with the app's sources (made once by the sessions service).</summary>
    IAgentSessions CreateSessions(SessionSources sources);
}