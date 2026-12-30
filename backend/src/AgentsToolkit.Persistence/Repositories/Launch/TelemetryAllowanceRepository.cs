using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>telemetry_allowed, by switch id.</summary>
internal sealed class TelemetryAllowanceRepository(AppDbContext context)
    : EntityRepository<TelemetryAllowance, string, TelemetryAllowanceEntity>(context), ITelemetryAllowanceRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(TelemetryAllowance item)
    {
        return item.SwitchId;
    }

    protected override TelemetryAllowance? ToItem(TelemetryAllowanceEntity entity)
    {
        return entity.ToAllowance();
    }

    protected override TelemetryAllowanceEntity ToEntity(TelemetryAllowance item)
    {
        return TelemetryAllowanceEntity.From(item);
    }
}
