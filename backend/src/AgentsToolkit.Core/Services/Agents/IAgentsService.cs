using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Agents;

/// <summary>The agents the tray knows, one of each kind: every one, by kind, or each with its own paths.</summary>
public interface IAgentsService
{
    /// <summary>Every agent, in the order of <see cref="AgentKinds.All" />.</summary>
    IReadOnlyList<IAgent> All { get; }

    ClaudeAgent Claude { get; }

    CodexAgent Codex { get; }

    AgyAgent Antigravity { get; }

    IAgent Find(AgentKind kind);
}