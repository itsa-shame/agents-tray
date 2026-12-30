using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Persistence.Entities.Accounts;

/// <summary>
///     accounts: a subscription of Claude, Codex or Antigravity, in the order by <see cref="Position" />. Schema 8 dropped
///     the encrypted setup tokens (protected_token): a Claude subscription that had one is a folder one since.
/// </summary>
internal sealed class AccountEntity : IPositionedEntity
{
    public required string AccountId { get; set; }

    public int Position { get; set; }

    public required string Agent { get; set; }

    public required string Name { get; set; }

    public bool IsMain { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The master of its agent (schema 8); a store where none of an agent is marked has its main one.</summary>
    public bool IsMaster { get; set; }

    /// <summary>Connected to the shared memory (schema 11); true for the rows of before.</summary>
    public bool SharedMemory { get; set; } = true;

    /// <summary>Connected to the shared toolkit (schema 12); true for the rows of before.</summary>
    public bool SharedToolkit { get; set; } = true;

    /// <summary>
    ///     The subscription; null for a bad id, an unknown agent or a name that is empty or too long. The rules between
    ///     subscriptions (main ones, reserved ids) are the reader's (<see cref="Mapping.AccountsMapper" />).
    /// </summary>
    public Account? ToAccount()
    {
        return Ids.IsAccountId(AccountId) && AgentKinds.Parse(Agent) is { } agent &&
               ValueChecks.Trimmed(Name, Account.MaxNameLength) is { } name
            ? new Account(AccountId, name, IsMain, CreatedAt)
                { Agent = agent, IsMaster = IsMaster, SharedMemory = SharedMemory, SharedToolkit = SharedToolkit }
            : null;
    }

    public static AccountEntity From(Account account)
    {
        return new AccountEntity
        {
            AccountId = account.Id,
            Agent = AgentKinds.Code(account.Agent),
            Name = account.Name,
            IsMain = account.IsMain,
            CreatedAt = account.CreatedAt,
            IsMaster = account.IsMaster,
            SharedMemory = account.SharedMemory,
            SharedToolkit = account.SharedToolkit
        };
    }
}
