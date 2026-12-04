using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Repositories.Settings;

/// <summary>The subscription tiles' looks, by subscription id.</summary>
public interface ITileLookRepository : IRepository<AccountTileLook, string>;
