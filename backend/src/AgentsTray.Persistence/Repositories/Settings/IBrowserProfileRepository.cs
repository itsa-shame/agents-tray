using AgentsTray.Domain.Config.Browsers;

namespace AgentsTray.Persistence.Repositories.Settings;

/// <summary>The subscriptions' browser profiles, by subscription key (<see cref="Domain.Accounts.SubscriptionKeys" />).</summary>
public interface IBrowserProfileRepository : IRepository<SubscriptionBrowser, string>;
