using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Repositories.Launch;

/// <summary>The telemetry switches left on, by id.</summary>
public interface ITelemetryAllowanceRepository : IRepository<TelemetryAllowance, string>;
