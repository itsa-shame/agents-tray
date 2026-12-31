using Traika.Domain.Config.Browsers;

namespace Traika.Persistence.Repositories.Settings;

/// <summary>The subscriptions' browser profiles, by subscription key (<see cref="Domain.Accounts.SubscriptionKeys" />).</summary>
public interface IBrowserProfileRepository : IRepository<SubscriptionBrowser, string>;
