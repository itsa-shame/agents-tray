namespace AgentsTray.Core.Accounts;

/// <summary>
/// A Claude subscription. The main one is Claude Code's own login (~/.claude); the others are
/// long-lived tokens from <c>claude setup-token</c>, stored encrypted.
/// </summary>
public sealed record Account(string Id, string Name, bool IsMain, string? ProtectedToken, DateTimeOffset CreatedAt)
{
    public const string DefaultMainName = "Main";

    public static Account Main(DateTimeOffset createdAt) => new(AccountsState.MainId, DefaultMainName, true, null, createdAt);
}

public sealed record AccountsState(IReadOnlyList<Account> Accounts, string DefaultAccountId)
{
    public const string MainId = "main";

    public static AccountsState Initial(DateTimeOffset now) => new([Account.Main(now)], MainId);

    public Account Default => Find(DefaultAccountId) ?? Accounts.First(account => account.IsMain);

    public Account? Find(string id) => Accounts.FirstOrDefault(account => account.Id == id);
}

public enum AccountError
{
    NameRequired,
    NameTooLong,
    NameTaken,
    TokenInvalid,
    NotFound,
    MainImmutable,
}

public sealed record OpResult<T>(T? Value, AccountError? Error)
{
    public bool IsOk => Error is null;

    public static OpResult<T> Ok(T value) => new(value, null);

    public static OpResult<T> Fail(AccountError error) => new(default, error);
}
