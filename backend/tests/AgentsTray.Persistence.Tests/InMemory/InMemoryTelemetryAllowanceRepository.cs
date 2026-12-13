using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.Launch;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryTelemetryAllowanceRepository()
    : InMemoryRepository<TelemetryAllowance, string>(allowance => allowance.SwitchId), ITelemetryAllowanceRepository;
