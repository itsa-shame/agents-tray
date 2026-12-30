using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Launch;

internal sealed class LaunchAgentEntityConfiguration : IEntityTypeConfiguration<LaunchAgentEntity>
{
    public void Configure(EntityTypeBuilder<LaunchAgentEntity> builder)
    {
        builder.ToTable("launch_agents");
        builder.HasKey(row => row.Agent);
    }
}
