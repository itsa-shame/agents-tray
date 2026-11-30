using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Accounts;

/// <summary>
///     A subscription of Claude, Codex or Antigravity. Claude's main one is Claude Code's own login
///     (~/.claude); its others are long-lived tokens from <c>claude setup-token</c>, stored encrypted. The
///     main Codex and Antigravity ones are their CLI's own login and folder (CODEX_HOME or ~/.codex;
///     ~/.gemini); their others each have a folder of their own in the app's data folder
///     (<see cref="Paths.AppPaths.FolderFor" />) and no token.
/// </summary>
public sealed record Account(string Id, string Name, bool IsMain, string? ProtectedToken, DateTimeOffset CreatedAt)
{
    public const string DefaultMainName = "Main";

    public AgentKind Agent { get; init; } = AgentKind.Claude;

    public static Account Main(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.MainId, DefaultMainName, true, null, createdAt);
    }

    public static Account CodexMain(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.CodexMainId, DefaultMainName, true, null, createdAt)
            { Agent = AgentKind.Codex };
    }

    public static Account AntigravityMain(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.AntigravityMainId, DefaultMainName, true, null, createdAt)
            { Agent = AgentKind.Antigravity };
    }

    /// <summary>The main account of an agent.</summary>
    public static Account MainOf(AgentKind agent, DateTimeOffset createdAt)
    {
        return agent switch
        {
            AgentKind.Codex => CodexMain(createdAt),
            AgentKind.Antigravity => AntigravityMain(createdAt),
            _ => Main(createdAt)
        };
    }
}

/// <summary>
///     Every subscription, with the default one of each agent: <see cref="DefaultAccountId" /> for Claude (the
///     name it always had in accounts.json), <see cref="DefaultCodexAccountId" /> and
///     <see cref="DefaultAntigravityAccountId" />. Ids are unique across agents.
/// </summary>
public sealed record AccountsState(IReadOnlyList<Account> Accounts, string DefaultAccountId)
{
    public const string MainId = "main";

    /// <summary>Codex's main account: the id its single login row always had (<see cref="AgentKinds.LoginId" />).</summary>
    public const string CodexMainId = "codex";

    /// <summary>Antigravity's main account: the id its single login row always had (<see cref="AgentKinds.LoginId" />).</summary>
    public const string AntigravityMainId = "antigravity";

    public string DefaultCodexAccountId { get; init; } = CodexMainId;

    public string DefaultAntigravityAccountId { get; init; } = AntigravityMainId;

    /// <summary>The default Claude subscription.</summary>
    public Account Default => DefaultFor(AgentKind.Claude);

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
}

public enum AccountError
{
    NameRequired,
    NameTooLong,
    NameTaken,
    TokenInvalid,
    NotFound,
    MainImmutable
}

public sealed record OpResult<T>(T? Value, AccountError? Error)
{
    public bool IsOk => Error is null;

    public static OpResult<T> Ok(T value)
    {
        return new OpResult<T>(value, null);
    }

    public static OpResult<T> Fail(AccountError error)
    {
        return new OpResult<T>(default, error);
    }
}