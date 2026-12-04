using AgentsTray.Persistence.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsTray.Persistence.Configurations.Settings;

internal sealed class TileLookEntityConfiguration : IEntityTypeConfiguration<TileLookEntity>
{
    public void Configure(EntityTypeBuilder<TileLookEntity> builder)
    {
        builder.ToTable("tile_looks");
        builder.HasKey(row => row.AccountId);
    }
}
