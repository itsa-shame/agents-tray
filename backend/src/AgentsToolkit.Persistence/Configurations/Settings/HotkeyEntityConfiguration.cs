using AgentsToolkit.Persistence.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Settings;

internal sealed class HotkeyEntityConfiguration : IEntityTypeConfiguration<HotkeyEntity>
{
    public void Configure(EntityTypeBuilder<HotkeyEntity> builder)
    {
        builder.ToTable("hotkeys");
        builder.HasKey(row => row.Action);
    }
}
