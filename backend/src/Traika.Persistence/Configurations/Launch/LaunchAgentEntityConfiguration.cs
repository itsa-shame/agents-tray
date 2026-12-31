using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Launch;

namespace Traika.Persistence.Configurations.Launch;

internal sealed class LaunchAgentEntityConfiguration : IEntityTypeConfiguration<LaunchAgentEntity>
{
    public void Configure(EntityTypeBuilder<LaunchAgentEntity> builder)
    {
        builder.ToTable("launch_agents");
        builder.HasKey(row => row.Agent);
    }
}
