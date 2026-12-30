using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Launch;

internal sealed class LaunchChoiceEntityConfiguration : IEntityTypeConfiguration<LaunchChoiceEntity>
{
    public void Configure(EntityTypeBuilder<LaunchChoiceEntity> builder)
    {
        builder.ToTable("launch_choices");
        builder.HasKey(row => new { row.Agent, row.AccountId });
        builder.HasOne<LaunchAgentEntity>()
            .WithMany()
            .HasForeignKey(row => row.Agent)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
