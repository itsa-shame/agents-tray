using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Settings;

namespace Traika.Persistence.Configurations.Settings;

internal sealed class BrowserProfileEntityConfiguration : IEntityTypeConfiguration<BrowserProfileEntity>
{
    public void Configure(EntityTypeBuilder<BrowserProfileEntity> builder)
    {
        builder.ToTable("browser_profiles");
        builder.HasKey(row => new { row.MachineId, row.AccountId });
        builder.Property(row => row.MachineId).HasDefaultValue(Domain.Config.Machines.MachineIds.Local);
    }
}
