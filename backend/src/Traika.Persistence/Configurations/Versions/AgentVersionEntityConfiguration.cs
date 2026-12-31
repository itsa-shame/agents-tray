using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Versions;

namespace Traika.Persistence.Configurations.Versions;

internal sealed class AgentVersionEntityConfiguration : IEntityTypeConfiguration<AgentVersionEntity>
{
    public void Configure(EntityTypeBuilder<AgentVersionEntity> builder)
    {
        builder.ToTable("agent_versions");
        builder.HasKey(row => row.Agent);
    }
}
