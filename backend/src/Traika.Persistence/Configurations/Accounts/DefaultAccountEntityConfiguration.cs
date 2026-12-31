using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Accounts;

namespace Traika.Persistence.Configurations.Accounts;

internal sealed class DefaultAccountEntityConfiguration : IEntityTypeConfiguration<DefaultAccountEntity>
{
    public void Configure(EntityTypeBuilder<DefaultAccountEntity> builder)
    {
        builder.ToTable("default_accounts");
        builder.HasKey(row => row.Agent);
        builder.Property(row => row.MachineId).HasDefaultValue(Domain.Config.Machines.MachineIds.Local);
    }
}
