using AgentsToolkit.Persistence.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Settings;

internal sealed class BrowserProfileEntityConfiguration : IEntityTypeConfiguration<BrowserProfileEntity>
{
    public void Configure(EntityTypeBuilder<BrowserProfileEntity> builder)
    {
        builder.ToTable("browser_profiles");
        builder.HasKey(row => new { row.MachineId, row.AccountId });
        builder.Property(row => row.MachineId).HasDefaultValue(Domain.Config.Machines.MachineIds.Local);
    }
}
