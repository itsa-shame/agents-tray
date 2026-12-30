using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Persistence.Repositories.Accounts;

/// <summary>The subscriptions of every agent, by id, in order. Removing one removes it as its agent's default.</summary>
public interface IAccountRepository : IOrderedRepository<Account, string>;
