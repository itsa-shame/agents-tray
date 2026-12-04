using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Accounts;

/// <summary>
///     Every subscription, with the default one of each agent: <see cref="DefaultAccountId" /> for Claude (the
///     name it always had in accounts.json), <see cref="DefaultCodexAccountId" /> and
///     <see cref="DefaultAntigravityAccountId" />. Ids are unique across agents; names are unique within an agent. Every
///     change returns a new state, or why it was refused (<see cref="AccountsChange" />).
/// </summary>
public sealed record AccountsState(IReadOnlyList<Account> Accounts, string DefaultAccountId)
{
    public string DefaultCodexAccountId { get; init; } = CodexMainId;

    public string DefaultAntigravityAccountId { get; init; } = AntigravityMainId;

    /// <summary>The default Claude subscription.</summary>
    public Account Default => DefaultFor(AgentKind.Claude);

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

    /// <summary>The default subscription of an agent.</summary>
    public Account DefaultFor(AgentKind agent)
    {
        var id = agent switch
        {
            AgentKind.Codex => DefaultCodexAccountId,
            AgentKind.Antigravity => DefaultAntigravityAccountId,
            _ => DefaultAccountId
        };
        return Find(id) is { } account && account.Agent == agent ? account : MainOf(agent);
    }

    public Account MainOf(AgentKind agent)
    {
        return Accounts.FirstOrDefault(account => account.IsMain && account.Agent == agent)
               ?? throw new InvalidOperationException($"{AgentKinds.DisplayName(agent)} has no subscriptions.");
    }

    public IReadOnlyList<Account> Of(AgentKind agent)
    {
        return Accounts.Where(account => account.Agent == agent).ToList();
    }

    public Account? Find(string id)
    {
        return Accounts.FirstOrDefault(account => account.Id == id);
    }

    /// <summary>A Claude subscription from a <c>claude setup-token</c> token, which is stored protected.</summary>
    public AccountsChange AddWithToken(string name, string token, ITokenProtector protector, DateTimeOffset now)
    {
        var cleanName = name.Trim();
        if (ValidateName(AgentKind.Claude, cleanName, null) is { } nameError) return AccountsChange.Fail(nameError);

        var cleanToken = token.Trim();
        if (!Account.IsValidToken(cleanToken)) return AccountsChange.Fail(AccountError.TokenInvalid);

        var account = new Account(NewId(cleanName), cleanName, false, protector.Protect(cleanToken), now);
        return AccountsChange.Ok(this with { Accounts = [.. Accounts, account] });
    }

    /// <summary>
    ///     A subscription of an agent whose other subscriptions live in folders of their own (
    ///     <see cref="AgentKinds.HasFolders" />): a name only, the login lives in its folder. It is the new state's
    ///     last account.
    /// </summary>
    public AccountsChange AddWithFolder(AgentKind agent, string name, DateTimeOffset now)
    {
        if (!AgentKinds.HasFolders(agent))
            throw new ArgumentException($"{AgentKinds.DisplayName(agent)} subscriptions are not folders.",
                nameof(agent));

        var cleanName = name.Trim();
        if (ValidateName(agent, cleanName, null) is { } nameError) return AccountsChange.Fail(nameError);

        var account = new Account(NewId(cleanName), cleanName, false, null, now) { Agent = agent };
        return AccountsChange.Ok(this with { Accounts = [.. Accounts, account] });
    }

    public AccountsChange Rename(string id, string newName)
    {
        if (Find(id) is not { } account) return AccountsChange.Fail(AccountError.NotFound);

        var cleanName = newName.Trim();
        if (ValidateName(account.Agent, cleanName, id) is { } error) return AccountsChange.Fail(error);

        return AccountsChange.Ok(this with
        {
            Accounts = Accounts.Select(a => a.Id == id ? a with { Name = cleanName } : a).ToList()
        });
    }

    /// <summary>A main subscription stays; a removed default gives way to its agent's main one.</summary>
    public AccountsChange Remove(string id)
    {
        var account = Find(id);
        if (account is null) return AccountsChange.Fail(AccountError.NotFound);

        if (account.IsMain) return AccountsChange.Fail(AccountError.MainImmutable);

        return AccountsChange.Ok(this with
        {
            Accounts = Accounts.Where(a => a.Id != id).ToList(),
            DefaultAccountId = DefaultAccountId == id ? MainId : DefaultAccountId,
            DefaultCodexAccountId = DefaultCodexAccountId == id ? CodexMainId : DefaultCodexAccountId,
            DefaultAntigravityAccountId = DefaultAntigravityAccountId == id
                ? AntigravityMainId
                : DefaultAntigravityAccountId
        });
    }

    /// <summary>Makes the account the default of its agent.</summary>
    public AccountsChange SetDefault(string id)
    {
        return Find(id) switch
        {
            null => AccountsChange.Fail(AccountError.NotFound),
            { Agent: AgentKind.Codex } => AccountsChange.Ok(this with { DefaultCodexAccountId = id }),
            { Agent: AgentKind.Antigravity } => AccountsChange.Ok(this with { DefaultAntigravityAccountId = id }),
            _ => AccountsChange.Ok(this with { DefaultAccountId = id })
        };
    }

    /// <summary>Names are unique within an agent: "Work" may be a Claude and a Codex subscription at once.</summary>
    private AccountError? ValidateName(AgentKind agent, string name, string? exceptId)
    {
        if (name.Length == 0) return AccountError.NameRequired;

        if (name.Length > Account.MaxNameLength) return AccountError.NameTooLong;

        var taken = Accounts.Any(a =>
            a.Agent == agent && a.Id != exceptId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        return taken ? AccountError.NameTaken : null;
    }

    private string NewId(string name)
    {
        return Ids.AccountIdFor(name, Accounts.Select(account => account.Id).Concat(ReservedIds));
    }
}