using AgentsToolkit.Persistence.Entities.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.History;

internal sealed class PinnedSessionEntityConfiguration : IEntityTypeConfiguration<PinnedSessionEntity>
{
    public void Configure(EntityTypeBuilder<PinnedSessionEntity> builder)
    {
        builder.ToTable("pinned_sessions");
        builder.HasKey(row => new { row.MachineId, row.SessionId });
        builder.Property(row => row.MachineId).HasDefaultValue(Domain.Config.Machines.MachineIds.Local);
    }
}
