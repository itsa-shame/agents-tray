using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Launch;

internal sealed class TelemetryAllowanceEntityConfiguration : IEntityTypeConfiguration<TelemetryAllowanceEntity>
{
    public void Configure(EntityTypeBuilder<TelemetryAllowanceEntity> builder)
    {
        builder.ToTable("telemetry_allowed");
        builder.HasKey(row => row.SwitchId);
    }
}
