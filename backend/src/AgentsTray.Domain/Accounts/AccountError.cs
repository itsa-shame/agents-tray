namespace AgentsTray.Domain.Accounts;

/// <summary>Why a change to the subscriptions was refused.</summary>
public enum AccountError
{
    NameRequired,
    NameTooLong,
    NameTaken,
    TokenInvalid,
    NotFound,
    MainImmutable,

    /// <summary>A Claude token was to become the master: it has no folder of its own to copy from.</summary>
    MasterNeedsFolder
}