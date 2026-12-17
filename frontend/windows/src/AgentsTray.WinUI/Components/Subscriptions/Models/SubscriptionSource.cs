using AgentsTray.Domain.Agents;

namespace AgentsTray.WinUI.Components.Subscriptions.Models;

/// <summary>A subscription a new one can take skills, rules and MCP servers from: its id on its machine, its name, its agent.</summary>
public sealed record SubscriptionSource(string Id, string Name, AgentKind Agent);
