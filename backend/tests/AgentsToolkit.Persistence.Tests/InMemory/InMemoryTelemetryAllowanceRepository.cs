using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.Launch;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryTelemetryAllowanceRepository()
    : InMemoryRepository<TelemetryAllowance, string>(allowance => allowance.SwitchId), ITelemetryAllowanceRepository;
