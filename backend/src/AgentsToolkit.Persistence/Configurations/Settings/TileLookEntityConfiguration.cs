using AgentsToolkit.Persistence.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Settings;

internal sealed class TileLookEntityConfiguration : IEntityTypeConfiguration<TileLookEntity>
{
    public void Configure(EntityTypeBuilder<TileLookEntity> builder)
    {
        builder.ToTable("tile_looks");
        builder.HasKey(row => new { row.MachineId, row.AccountId });
        builder.Property(row => row.MachineId).HasDefaultValue(Domain.Config.Machines.MachineIds.Local);
    }
}
