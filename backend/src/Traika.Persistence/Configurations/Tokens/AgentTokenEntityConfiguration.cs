using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Traika.Persistence.Entities.Tokens;

namespace Traika.Persistence.Configurations.Tokens;

/// <summary>The subscriptions are owned rows in a table of their own, keyed by a generated id.</summary>
internal sealed class AgentTokenEntityConfiguration : IEntityTypeConfiguration<AgentTokenEntity>
{
    private const string GeneratedId = "Id";

    public void Configure(EntityTypeBuilder<AgentTokenEntity> builder)
    {
        builder.ToTable("agent_tokens");
        builder.HasKey(row => row.TokenId);
        builder.OwnsMany(row => row.Subscriptions, subscription =>
        {
            subscription.ToTable("agent_token_subscriptions");
            subscription.WithOwner().HasForeignKey(nameof(AgentTokenEntity.TokenId));
            subscription.Property<int>(GeneratedId);
            subscription.HasKey(GeneratedId);
        });
    }
}
