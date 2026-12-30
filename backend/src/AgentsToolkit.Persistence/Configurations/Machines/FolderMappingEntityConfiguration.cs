using AgentsToolkit.Persistence.Entities.Machines;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Machines;

/// <summary>A mapping belongs to its machine's row (removed with it); a local folder has one copy per machine.</summary>
internal sealed class FolderMappingEntityConfiguration : IEntityTypeConfiguration<FolderMappingEntity>
{
    public void Configure(EntityTypeBuilder<FolderMappingEntity> builder)
    {
        builder.ToTable("folder_mappings");
        builder.HasKey(row => new { row.MachineId, row.LocalFolder });
        builder.HasOne<MachineEntity>()
            .WithMany()
            .HasForeignKey(row => row.MachineId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
