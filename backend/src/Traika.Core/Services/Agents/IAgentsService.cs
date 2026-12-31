using Traika.Core.Services.Agents.Abstractions;
using Traika.Core.Services.Agents.Antigravity;
using Traika.Core.Services.Agents.Claude;
using Traika.Core.Services.Agents.Codex;
using Traika.Domain.Agents;

namespace Traika.Core.Services.Agents;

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