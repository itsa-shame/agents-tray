using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Machines;

namespace Traika.Persistence.Configurations.Machines;

internal sealed class MachineEntityConfiguration : IEntityTypeConfiguration<MachineEntity>
{
    public void Configure(EntityTypeBuilder<MachineEntity> builder)
    {
        builder.ToTable("machines");
        builder.HasKey(row => row.MachineId);
    }
}
