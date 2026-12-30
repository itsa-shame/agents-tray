using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>The subscriptions' own launch methods, by agent and subscription.</summary>
public interface ILaunchMethodRepository : IRepository<LaunchMethodChoice, LaunchMethodKey>;
