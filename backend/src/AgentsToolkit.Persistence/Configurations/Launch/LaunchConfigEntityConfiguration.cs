using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Launch;

/// <summary>
///     A configuration belongs to its agent's launch_agents row (removed with it); its flags and variables are owned
///     rows in tables of their own, keyed by a generated id and pointing back at the configuration.
/// </summary>
internal sealed class LaunchConfigEntityConfiguration : IEntityTypeConfiguration<LaunchConfigEntity>
{
    private const string GeneratedId = "Id";

    public void Configure(EntityTypeBuilder<LaunchConfigEntity> builder)
    {
        builder.ToTable("launch_configs");
        builder.HasKey(row => new { row.Agent, row.ConfigId });
        builder.HasOne<LaunchAgentEntity>()
            .WithMany()
            .HasForeignKey(row => row.Agent)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(row => row.Arguments, argument =>
        {
            argument.ToTable("launch_arguments");
            argument.WithOwner().HasForeignKey(nameof(LaunchConfigEntity.Agent), nameof(LaunchConfigEntity.ConfigId));
            argument.Property<int>(GeneratedId);
            argument.HasKey(GeneratedId);
        });
        builder.OwnsMany(row => row.Variables, variable =>
        {
            variable.ToTable("launch_variables");
            variable.WithOwner().HasForeignKey(nameof(LaunchConfigEntity.Agent), nameof(LaunchConfigEntity.ConfigId));
            variable.Property<int>(GeneratedId);
            variable.HasKey(GeneratedId);
        });
    }
}
