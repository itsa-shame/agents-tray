using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>The telemetry switches left on, by id.</summary>
public interface ITelemetryAllowanceRepository : IRepository<TelemetryAllowance, string>;
