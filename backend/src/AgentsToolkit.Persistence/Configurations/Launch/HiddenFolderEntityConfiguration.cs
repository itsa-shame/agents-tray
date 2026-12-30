using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.Launch;

internal sealed class HiddenFolderEntityConfiguration : IEntityTypeConfiguration<HiddenFolderEntity>
{
    public void Configure(EntityTypeBuilder<HiddenFolderEntity> builder)
    {
        builder.ToTable("hidden_folders");
        builder.HasKey(row => row.Folder);
    }
}
