using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Accounts;

/// <summary>
///     Every subscription, with the default one of each agent: <see cref="DefaultAccountId" /> for Claude (the
///     name it always had in accounts.json), <see cref="DefaultCodexAccountId" /> and
///     <see cref="DefaultAntigravityAccountId" />, each a key (<see cref="SubscriptionKeys" />: a server's subscription may
///     be the local user's default). Ids are unique across agents within a machine; names are unique within an agent.
///     The local backend publishes this computer's subscriptions with every connected server's after them
///     (<see cref="WithServer" />); every change is made on one machine's own state and returns a new state, or why it was
///     refused (<see cref="AccountsChange" />).
/// </summary>
public sealed record AccountsState(IReadOnlyList<Account> Accounts, string DefaultAccountId)
{
    public string DefaultCodexAccountId { get; init; } = CodexMainId;

    public string DefaultAntigravityAccountId { get; init; } = AntigravityMainId;

    /// <summary>The default Claude subscription.</summary>
    public Account Default => DefaultFor(AgentKind.Claude);

    /// <summary>The ids of this computer's subscriptions.</summary>
    public IReadOnlyList<string> LocalIds =>
        Accounts.Where(account => account.IsLocal).Select(account => account.Id).ToList();

    public const string MainId = "main";

    /// <summary>Codex's main account: the id its single login row always had (<see cref="AgentKinds.LoginId" />).</summary>
    public const string CodexMainId = "codex";

    /// <summary>Antigravity's main account: the id its single login row always had (<see cref="AgentKinds.LoginId" />).</summary>
    public const string AntigravityMainId = "antigravity";

    /// <summary>
    ///     Ids a new subscription never gets: the main accounts' and the agents' login rows (usage and the
    ///     default are keyed by id across agents), and "claude" for symmetry.
    /// </summary>
    public static readonly IReadOnlySet<string> ReservedIds = new HashSet<string>(StringComparer.Ordinal)
    {
        MainId, CodexMainId, AgentKinds.LoginId(AgentKind.Antigravity), AgentKinds.Code(AgentKind.Claude)
    };

    public static AccountsState Initial(DateTimeOffset now)
    {
        return new AccountsState([Account.Main(now), Account.CodexMain(now), Account.AntigravityMain(now)], MainId);
    }

    /// <summary>The id of an agent's main account.</summary>
    public static string MainIdOf(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => CodexMainId,
            AgentKind.Antigravity => AntigravityMainId,
            _ => MainId
        };
    }

    /// <summary>
    ///     The default subscription of an agent: the one its default key names while it is listed (a server's only while
    ///     its subscriptions are), else this computer's main one.
    /// </summary>
    public Account DefaultFor(AgentKind agent)
    {
        return FindKey(DefaultKeyOf(agent)) is { } account && account.Agent == agent ? account : MainOf(agent);
    }

    /// <summary>The agent's default as stored: a key, which may name a subscription not listed here (a server's).</summary>
    public string DefaultKeyOf(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Codex => DefaultCodexAccountId,
            AgentKind.Antigravity => DefaultAntigravityAccountId,
            _ => DefaultAccountId
        };
    }

    /// <summary>This computer's main subscription of the agent (any machine's when this computer has none listed).</summary>
    public Account MainOf(AgentKind agent)
    {
        return Accounts.FirstOrDefault(account => account.IsMain && account.Agent == agent && account.IsLocal)
               ?? Accounts.FirstOrDefault(account => account.IsMain && account.Agent == agent)
               ?? throw new InvalidOperationException($"{AgentKinds.DisplayName(agent)} has no subscriptions.");
    }

    /// <summary>
    ///     This computer's master subscription of the agent (<see cref="Account.IsMaster" />; a server's own state: the
    ///     server's): the one marked, else its main one.
    /// </summary>
    public Account MasterOf(AgentKind agent)
    {
        return Accounts.FirstOrDefault(account =>
                   account is { IsMaster: true, IsLocal: true } && account.Agent == agent)
               ?? MainOf(agent);
    }

    /// <summary>
    ///     The agent's master on <paramref name="machineId" /> (null = this computer) as published: the one marked, else
    ///     that machine's main one (a server of an earlier version marks none); null when the machine lists none.
    /// </summary>
    public Account? MasterOn(string? machineId, AgentKind agent)
    {
        var listed = Accounts.Where(account => account.Agent == agent &&
                                               Config.Machines.MachineIds.IsLocal(account.MachineId) ==
                                               Config.Machines.MachineIds.IsLocal(machineId) &&
                                               (Config.Machines.MachineIds.IsLocal(machineId) ||
                                                account.MachineId == machineId))
            .ToList();
        return listed.FirstOrDefault(account => account.IsMaster)
               ?? listed.FirstOrDefault(account => account.IsMain);
    }

    /// <summary>The agent's subscriptions, of every machine listed.</summary>
    public IReadOnlyList<Account> Of(AgentKind agent)
    {
        return Accounts.Where(account => account.Agent == agent).ToList();
    }

    /// <summary>This computer's subscription with the id (a server's own state: the server's).</summary>
    public Account? Find(string id)
    {
        return Accounts.FirstOrDefault(account => account.Id == id && account.IsLocal);
    }

    /// <summary>The subscription with the id on <paramref name="machineId" /> (null = this computer).</summary>
    public Account? Find(string? machineId, string id)
    {
        return FindKey(SubscriptionKeys.Of(machineId, id));
    }

    /// <summary>The subscription a key names (<see cref="SubscriptionKeys" />).</summary>
    public Account? FindKey(string? key)
    {
        return key is null ? null : Accounts.FirstOrDefault(account => account.Key == key);
    }

    /// <summary>
    ///     These subscriptions with a server's after them, each stamped with <paramref name="machineId" />: what the local
    ///     backend publishes. The server's own defaults are its own business; the local user's stay.
    /// </summary>
    public AccountsState WithServer(string machineId, IEnumerable<Account> serverAccounts)
    {
        return this with
        {
            Accounts = [.. Accounts, .. serverAccounts.Select(account => account with { MachineId = machineId })]
        };
    }

    /// <summary>
    ///     A subscription in a folder of its own (<see cref="AgentKinds.HasFolders" />; Claude's: a CLAUDE_CONFIG_DIR): a
    ///     name only, the login lives in its folder. It is the new state's last account.
    /// </summary>
    public AccountsChange AddWithFolder(AgentKind agent, string name, DateTimeOffset now)
    {
        if (!AgentKinds.HasFolders(agent))
            throw new ArgumentException($"{AgentKinds.DisplayName(agent)} subscriptions are not folders.",
                nameof(agent));

        var cleanName = name.Trim();
        if (ValidateName(agent, cleanName, null) is { } nameError) return AccountsChange.Fail(nameError);

        var account = new Account(NewId(cleanName), cleanName, false, now) { Agent = agent };
        return AccountsChange.Ok(this with { Accounts = [.. Accounts, account] });
    }

    public AccountsChange Rename(string id, string newName)
    {
        if (Find(id) is not { } account) return AccountsChange.Fail(AccountError.NotFound);

        var cleanName = newName.Trim();
        if (ValidateName(account.Agent, cleanName, id) is { } error) return AccountsChange.Fail(error);

        return AccountsChange.Ok(this with
        {
            Accounts = Accounts.Select(a => a.Id == id && a.IsLocal ? a with { Name = cleanName } : a).ToList()
        });
    }

    /// <summary>
    ///     Makes this computer's subscription the master of its agent, the others of that agent on this computer no longer
    ///     are.
    /// </summary>
    public AccountsChange SetMaster(string id)
    {
        if (Find(id) is not { } account) return AccountsChange.Fail(AccountError.NotFound);

        return AccountsChange.Ok(this with
        {
            Accounts = Accounts.Select(a => a.IsLocal && a.Agent == account.Agent
                    ? a with { IsMaster = a.Id == id }
                    : a)
                .ToList()
        });
    }

    /// <summary>Connects this computer's subscription to the shared memory, or takes it off (<see cref="Account.SharedMemory" />).</summary>
    public AccountsChange SetSharedMemory(string id, bool connected)
    {
        if (Find(id) is null) return AccountsChange.Fail(AccountError.NotFound);

        return AccountsChange.Ok(this with
        {
            Accounts = Accounts.Select(a => a.IsLocal && a.Id == id ? a with { SharedMemory = connected } : a).ToList()
        });
    }

    /// <summary>Connects the machine's subscription to the shared toolkit, or takes it off (<see cref="Account.SharedToolkit" />).</summary>
    public AccountsChange SetSharedToolkit(string id, bool connected)
    {
        if (Find(id) is null) return AccountsChange.Fail(AccountError.NotFound);

        return AccountsChange.Ok(this with
        {
            Accounts = Accounts.Select(a => a.IsLocal && a.Id == id ? a with { SharedToolkit = connected } : a).ToList()
        });
    }

    /// <summary>
    ///     A main subscription stays; a removed default gives way to its agent's main one, and so does a removed master.
    /// </summary>
    public AccountsChange Remove(string id)
    {
        var account = Find(id);
        if (account is null) return AccountsChange.Fail(AccountError.NotFound);

        if (account.IsMain) return AccountsChange.Fail(AccountError.MainImmutable);

        var left = Accounts.Where(a => a.Id != id || !a.IsLocal).ToList();
        if (account.IsMaster)
            left = left.Select(a => a is { IsMain: true, IsLocal: true } && a.Agent == account.Agent
                    ? a with { IsMaster = true }
                    : a)
                .ToList();

        return AccountsChange.Ok(this with
        {
            Accounts = left,
            DefaultAccountId = DefaultAccountId == id ? MainId : DefaultAccountId,
            DefaultCodexAccountId = DefaultCodexAccountId == id ? CodexMainId : DefaultCodexAccountId,
            DefaultAntigravityAccountId = DefaultAntigravityAccountId == id
                ? AntigravityMainId
                : DefaultAntigravityAccountId
        });
    }

    /// <summary>Makes this computer's subscription the default of its agent.</summary>
    public AccountsChange SetDefault(string id)
    {
        return Find(id) is { } account ? SetDefaultTo(account) : AccountsChange.Fail(AccountError.NotFound);
    }

    /// <summary>
    ///     Makes <paramref name="account" /> the default of its agent, by its key: also a server's subscription, which the
    ///     caller found among the server's (this state does not list it).
    /// </summary>
    public AccountsChange SetDefaultTo(Account account)
    {
        var key = account.Key;
        return account.Agent switch
        {
            AgentKind.Codex => AccountsChange.Ok(this with { DefaultCodexAccountId = key }),
            AgentKind.Antigravity => AccountsChange.Ok(this with { DefaultAntigravityAccountId = key }),
            _ => AccountsChange.Ok(this with { DefaultAccountId = key })
        };
    }

    /// <summary>Every default naming a subscription of <paramref name="machineId" /> back to the agent's main one.</summary>
    public AccountsState WithoutDefaultsOn(string machineId)
    {
        return this with
        {
            DefaultAccountId = SubscriptionKeys.IsOn(DefaultAccountId, machineId) ? MainId : DefaultAccountId,
            DefaultCodexAccountId = SubscriptionKeys.IsOn(DefaultCodexAccountId, machineId)
                ? CodexMainId
                : DefaultCodexAccountId,
            DefaultAntigravityAccountId = SubscriptionKeys.IsOn(DefaultAntigravityAccountId, machineId)
                ? AntigravityMainId
                : DefaultAntigravityAccountId
        };
    }

    /// <summary>Names are unique within an agent: "Work" may be a Claude and a Codex subscription at once.</summary>
    private AccountError? ValidateName(AgentKind agent, string name, string? exceptId)
    {
        if (name.Length == 0) return AccountError.NameRequired;

        if (name.Length > Account.MaxNameLength) return AccountError.NameTooLong;

        var taken = Accounts.Any(a =>
            a.Agent == agent && a.IsLocal && a.Id != exceptId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        return taken ? AccountError.NameTaken : null;
    }

    private string NewId(string name)
    {
        return Ids.AccountIdFor(name, Accounts.Where(account => account.IsLocal).Select(account => account.Id).Concat(ReservedIds));
    }
}