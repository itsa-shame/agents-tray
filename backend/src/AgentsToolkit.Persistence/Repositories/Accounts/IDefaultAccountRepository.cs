using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Persistence.Repositories.Accounts;

/// <summary>
///     Each agent's default subscription, by agent. The subscription must be stored (<see cref="IAccountRepository" />)
///     by the time the unit of work commits.
/// </summary>
public interface IDefaultAccountRepository : IRepository<DefaultAccount, AgentKind>;
