using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Models;

/// <summary>A folder of an agent (a subscription's) the import reads, with the agent's own reader of it.</summary>
/// <param name="Agent">Whose folder it is.</param>
/// <param name="Source">The agent's reader of its own memory.</param>
/// <param name="Path">The folder: Claude Code's configuration folder, Codex's home, Antigravity's <c>.gemini</c>.</param>
public sealed record AgentMemoryFolder(AgentKind Agent, IAgentMemorySource Source, string Path);
