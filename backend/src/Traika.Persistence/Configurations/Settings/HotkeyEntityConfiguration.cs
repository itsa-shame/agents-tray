using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Settings;

namespace Traika.Persistence.Configurations.Settings;

internal sealed class HotkeyEntityConfiguration : IEntityTypeConfiguration<HotkeyEntity>
{
    public void Configure(EntityTypeBuilder<HotkeyEntity> builder)
    {
        builder.ToTable("hotkeys");
        builder.HasKey(row => row.Action);
    }
}
