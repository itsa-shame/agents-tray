using Traika.Domain.Config;
using Traika.Persistence.Repositories.Launch;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryTelemetryAllowanceRepository()
    : InMemoryRepository<TelemetryAllowance, string>(allowance => allowance.SwitchId), ITelemetryAllowanceRepository;
