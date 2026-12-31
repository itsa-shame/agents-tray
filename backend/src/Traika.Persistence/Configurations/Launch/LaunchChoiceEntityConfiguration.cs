using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Launch;

namespace Traika.Persistence.Configurations.Launch;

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
