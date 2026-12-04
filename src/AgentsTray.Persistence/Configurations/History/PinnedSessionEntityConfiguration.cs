using AgentsTray.Persistence.Entities.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsTray.Persistence.Configurations.History;

internal sealed class PinnedSessionEntityConfiguration : IEntityTypeConfiguration<PinnedSessionEntity>
{
    public void Configure(EntityTypeBuilder<PinnedSessionEntity> builder)
    {
        builder.ToTable("pinned_sessions");
        builder.HasKey(row => row.SessionId);
    }
}
