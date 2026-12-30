using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Launch;

internal sealed class LaunchMethodEntityConfiguration : IEntityTypeConfiguration<LaunchMethodEntity>
{
    public void Configure(EntityTypeBuilder<LaunchMethodEntity> builder)
    {
        builder.ToTable("launch_methods");
        builder.HasKey(row => new { row.Agent, row.MachineId, row.AccountId });
        builder.Property(row => row.MachineId).HasDefaultValue(Domain.Config.Machines.MachineIds.Local);
    }
}
