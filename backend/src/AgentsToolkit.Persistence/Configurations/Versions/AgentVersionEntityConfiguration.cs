using AgentsToolkit.Persistence.Entities.Versions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Versions;

internal sealed class AgentVersionEntityConfiguration : IEntityTypeConfiguration<AgentVersionEntity>
{
    public void Configure(EntityTypeBuilder<AgentVersionEntity> builder)
    {
        builder.ToTable("agent_versions");
        builder.HasKey(row => row.Agent);
    }
}
