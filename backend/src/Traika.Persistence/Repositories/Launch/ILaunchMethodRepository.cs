using Traika.Domain.Launch.Methods;

namespace Traika.Persistence.Repositories.Launch;

/// <summary>The subscriptions' own launch methods, by agent and subscription.</summary>
public interface ILaunchMethodRepository : IRepository<LaunchMethodChoice, LaunchMethodKey>;
