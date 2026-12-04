using AgentsTray.Persistence.Entities.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentsTray.Persistence.Configurations.Accounts;

internal sealed class DefaultAccountEntityConfiguration : IEntityTypeConfiguration<DefaultAccountEntity>
{
    public void Configure(EntityTypeBuilder<DefaultAccountEntity> builder)
    {
        builder.ToTable("default_accounts");
        builder.HasKey(row => row.Agent);
        builder.HasOne<AccountEntity>()
            .WithMany()
            .HasForeignKey(row => row.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
