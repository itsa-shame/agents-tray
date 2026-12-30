using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.Settings;

/// <summary>The subscription tiles' looks, by subscription key (<see cref="Domain.Accounts.SubscriptionKeys" />).</summary>
public interface ITileLookRepository : IRepository<AccountTileLook, string>;
