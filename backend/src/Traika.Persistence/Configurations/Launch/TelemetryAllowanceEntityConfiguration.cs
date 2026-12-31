using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Launch;

namespace Traika.Persistence.Configurations.Launch;

internal sealed class TelemetryAllowanceEntityConfiguration : IEntityTypeConfiguration<TelemetryAllowanceEntity>
{
    public void Configure(EntityTypeBuilder<TelemetryAllowanceEntity> builder)
    {
        builder.ToTable("telemetry_allowed");
        builder.HasKey(row => row.SwitchId);
    }
}
