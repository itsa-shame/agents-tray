namespace AgentsToolkit.Domain.Accounts;

/// <summary>A change to the subscriptions: the new state, or why the change was refused.</summary>
public sealed record AccountsChange(AccountsState? Value, AccountError? Error)
{
    public bool IsOk => Error is null;

    public static AccountsChange Ok(AccountsState value)
    {
        return new AccountsChange(value, null);
    }

    public static AccountsChange Fail(AccountError error)
    {
        return new AccountsChange(null, error);
    }
}