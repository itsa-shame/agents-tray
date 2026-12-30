using AgentsToolkit.Persistence.Entities.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsToolkit.Persistence.Configurations.History;

internal sealed class HistoryFolderEntityConfiguration : IEntityTypeConfiguration<HistoryFolderEntity>
{
    public void Configure(EntityTypeBuilder<HistoryFolderEntity> builder)
    {
        builder.ToTable("history_folders", table => table.HasCheckConstraint("ck_history_folders_kind",
            $"kind in ('{HistoryFolderEntity.PinnedKind}', '{HistoryFolderEntity.HiddenKind}')"));
        builder.HasKey(row => row.Folder);
    }
}
