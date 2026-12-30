using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Agents;

/// <summary>The agents of this machine, made once at start and shared (they keep no state between calls).</summary>
public sealed class AgentsService(ClaudeAgent claude, CodexAgent codex, AgyAgent antigravity) : IAgentsService
{
    public IReadOnlyList<IAgent> All { get; } = [claude, codex, antigravity];

    public ClaudeAgent Claude => claude;

    public CodexAgent Codex => codex;

    public AgyAgent Antigravity => antigravity;

    public IAgent Find(AgentKind kind)
    {
        return All.First(agent => agent.Kind == kind);
    }

    public static AgentsService For(AgentMachine machine, ClaudePaths claude, CodexPaths codex,
        AntigravityPaths antigravity)
    {
        return new AgentsService(new ClaudeAgent(claude, machine), new CodexAgent(codex, machine),
            new AgyAgent(antigravity, machine));
    }

    /// <summary>The agents with this machine's folders, PATH and the agents' own folder variables.</summary>
    public static AgentsService Default()
    {
        return For(AgentMachine.Current(), ClaudePaths.Default(), CodexPaths.Default(), AntigravityPaths.Default());
    }
}