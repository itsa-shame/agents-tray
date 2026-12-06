using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Accounts;

/// <summary>An agent's default subscription (<see cref="AccountsState.DefaultFor" />).</summary>
public sealed record DefaultAccount(AgentKind Agent, string AccountId);
