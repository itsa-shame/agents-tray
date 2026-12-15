using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Persistence.Repositories;

namespace AgentsTray.Persistence.Mapping;

/// <summary>
///     <see cref="AccountsState" /> to and from the repositories. Reading keeps the rules accounts.json had: Claude's main
///     subscription first (with its stored name and creation time), then the stored ones in order, the main Codex and
///     Antigravity ones where stored, else last. A Claude subscription besides the main one is a token or (none) a folder,
///     none may take a reserved id, a repeated id is dropped; each agent has one master (its main one where none is
///     marked); an agent's default that names none of its
///     subscriptions is its main one, unless it names a server's (schema 5: kept as the local user chose it; the server
///     says whether the subscription is still there). Writing changes only what differs from the store.
/// </summary>
public static class AccountsMapper
{
    /// <summary>The subscriptions; null before they were first saved.</summary>
    public static AccountsState? Read(IUnitOfWork work, DateTimeOffset now)
    {
        var stored = work.Accounts.FindAll();
        if (stored.Count == 0) return null;

        var storedMain = stored.FirstOrDefault(account =>
            account is { IsMain: true, Id: AccountsState.MainId, Agent: AgentKind.Claude });
        var accounts = new List<Account>
        {
            Account.Main(storedMain?.CreatedAt ?? now) with
            {
                Name = storedMain?.Name ?? Account.DefaultMainName, IsMaster = storedMain?.IsMaster ?? false
            }
        };
        foreach (var account in stored.Where(account => Belongs(account, accounts))) accounts.Add(account);

        foreach (var agent in AgentKinds.All.Where(agent =>
                     AgentKinds.HasFolders(agent) && !accounts.Any(account => account.IsMain && account.Agent == agent)))
            accounts.Add(Account.MainOf(agent, now) with { IsMaster = false });

        var defaults = work.DefaultAccounts.FindAll();
        return new AccountsState(OneMasterEach(accounts), DefaultOf(accounts, defaults, AgentKind.Claude))
        {
            DefaultCodexAccountId = DefaultOf(accounts, defaults, AgentKind.Codex),
            DefaultAntigravityAccountId = DefaultOf(accounts, defaults, AgentKind.Antigravity)
        };
    }

    /// <summary>Brings the store to <paramref name="state" />; <see cref="IUnitOfWork.Commit" /> saves it.</summary>
    public static void Write(IUnitOfWork work, AccountsState state)
    {
        ItemSync.Apply(work.Accounts, state.Accounts, account => account.Id);
        ItemSync.Apply(work.DefaultAccounts,
            AgentKinds.All.Where(AgentKinds.HasSubscriptions)
                .Select(agent => DefaultAccount.Of(agent, state.DefaultKeyOf(agent)) is { MachineId: not null } server
                    ? server
                    : new DefaultAccount(agent, state.DefaultFor(agent).Id)),
            entry => entry.Agent);
    }

    /// <param name="taken">The subscriptions taken so far: a repeated id is dropped.</param>
    private static bool Belongs(Account account, IReadOnlyList<Account> taken)
    {
        if (taken.Any(known => known.Id == account.Id)) return false;

        return account.Agent switch
        {
            // A token, or (no token) a folder of its own.
            AgentKind.Claude => !account.IsMain && (account.ProtectedToken is null ||
                                                    !string.IsNullOrWhiteSpace(account.ProtectedToken)) &&
                                !AccountsState.ReservedIds.Contains(account.Id),
            var agent when AgentKinds.HasFolders(agent) => account.IsMain
                ? account.Id == AccountsState.MainIdOf(agent)
                : !AccountsState.ReservedIds.Contains(account.Id),
            _ => false
        };
    }

    /// <summary>
    ///     One master per agent: the first marked one that can be (a store before schema 8 marks none, and a Claude token
    ///     never counts), else the agent's main one.
    /// </summary>
    private static List<Account> OneMasterEach(IReadOnlyList<Account> accounts)
    {
        var masters = AgentKinds.All
            .Select(agent => accounts.FirstOrDefault(a => a.Agent == agent && a.IsMaster && a.CanBeMaster)
                             ?? accounts.FirstOrDefault(a => a.Agent == agent && a.IsMain))
            .OfType<Account>()
            .Select(account => account.Id)
            .ToHashSet(StringComparer.Ordinal);
        return accounts.Select(account => account with { IsMaster = masters.Contains(account.Id) }).ToList();
    }

    /// <summary>The stored default when it names a subscription of that agent, else the agent's main one.</summary>
    private static string DefaultOf(IReadOnlyList<Account> accounts, IReadOnlyList<DefaultAccount> defaults,
        AgentKind agent)
    {
        var saved = defaults.FirstOrDefault(entry => entry.Agent == agent);
        if (saved is { MachineId: not null }) return saved.Key;

        return accounts.Any(account => account.Agent == agent && account.Id == saved?.AccountId)
            ? saved!.AccountId
            : AccountsState.MainIdOf(agent);
    }
}
