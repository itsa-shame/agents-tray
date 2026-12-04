using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Settings.Models;

/// <summary>The default subscription or login: its tile's id and its agent.</summary>
public sealed record DefaultChoice(string Id, AgentKind Agent);