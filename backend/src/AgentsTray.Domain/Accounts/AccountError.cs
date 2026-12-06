namespace AgentsTray.Domain.Accounts;

/// <summary>Why a change to the subscriptions was refused.</summary>
public enum AccountError
{
    NameRequired,
    NameTooLong,
    NameTaken,
    TokenInvalid,
    NotFound,
    MainImmutable
}