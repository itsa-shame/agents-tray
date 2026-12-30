using AgentsToolkit.Persistence.Entities.Machines;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Machines;

internal sealed class MachineEntityConfiguration : IEntityTypeConfiguration<MachineEntity>
{
    public void Configure(EntityTypeBuilder<MachineEntity> builder)
    {
        builder.ToTable("machines");
        builder.HasKey(row => row.MachineId);
    }
}
