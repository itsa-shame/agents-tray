using AgentsToolkit.Persistence.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Settings;

internal sealed class GeneralSettingsEntityConfiguration : IEntityTypeConfiguration<GeneralSettingsEntity>
{
    public void Configure(EntityTypeBuilder<GeneralSettingsEntity> builder)
    {
        builder.ToTable("general_settings", table =>
            table.HasCheckConstraint("ck_general_settings_single_row", $"id = {GeneralSettingsEntity.SingleId}"));
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).ValueGeneratedNever();
    }
}
