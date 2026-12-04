using AgentsTray.Core.Services.Agents.Abstractions;
using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Agents;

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