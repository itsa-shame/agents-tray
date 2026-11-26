using System.Text.RegularExpressions;

namespace AgentsTray.Core.Accounts;

/// <summary>Changes to the subscription list. Every operation returns a new state.</summary>
public static partial class AccountOps
{
    public const int MaxNameLength = 32;
    private const int MaxSlugLength = 30;
    private const int MinTokenLength = 30;
    private const int MaxTokenLength = 512;
    private const string TokenPrefix = "sk-ant-";

    public static OpResult<AccountsState> Add(
        AccountsState state, string name, string token, ITokenProtector protector, DateTimeOffset now)
    {
        var cleanName = name.Trim();
        if (ValidateName(state, cleanName, exceptId: null) is { } nameError)
        {
            return OpResult<AccountsState>.Fail(nameError);
        }

        var cleanToken = token.Trim();
        if (!IsValidToken(cleanToken))
        {
            return OpResult<AccountsState>.Fail(AccountError.TokenInvalid);
        }

        var id = SlugFor(cleanName, state.Accounts.Select(account => account.Id));
        var account = new Account(id, cleanName, false, protector.Protect(cleanToken), now);
        return OpResult<AccountsState>.Ok(state with { Accounts = [.. state.Accounts, account] });
    }

    public static OpResult<AccountsState> Remove(AccountsState state, string id)
    {
        var account = state.Find(id);
        if (account is null)
        {
            return OpResult<AccountsState>.Fail(AccountError.NotFound);
        }

        if (account.IsMain)
        {
            return OpResult<AccountsState>.Fail(AccountError.MainImmutable);
        }

        return OpResult<AccountsState>.Ok(state with
        {
            Accounts = state.Accounts.Where(a => a.Id != id).ToList(),
            DefaultAccountId = state.DefaultAccountId == id ? AccountsState.MainId : state.DefaultAccountId,
        });
    }

    public static OpResult<AccountsState> Rename(AccountsState state, string id, string newName)
    {
        if (state.Find(id) is null)
        {
            return OpResult<AccountsState>.Fail(AccountError.NotFound);
        }

        var cleanName = newName.Trim();
        if (ValidateName(state, cleanName, exceptId: id) is { } error)
        {
            return OpResult<AccountsState>.Fail(error);
        }

        return OpResult<AccountsState>.Ok(state with
        {
            Accounts = state.Accounts.Select(a => a.Id == id ? a with { Name = cleanName } : a).ToList(),
        });
    }

    public static OpResult<AccountsState> SetDefault(AccountsState state, string id) =>
        state.Find(id) is null
            ? OpResult<AccountsState>.Fail(AccountError.NotFound)
            : OpResult<AccountsState>.Ok(state with { DefaultAccountId = id });

    public static bool IsValidToken(string token) =>
        token.StartsWith(TokenPrefix, StringComparison.Ordinal)
        && token.Length is >= MinTokenLength and <= MaxTokenLength
        && token.All(c => c is > ' ' and < '\u007f');

    internal static AccountError? ValidateName(AccountsState state, string name, string? exceptId)
    {
        if (name.Length == 0)
        {
            return AccountError.NameRequired;
        }

        if (name.Length > MaxNameLength)
        {
            return AccountError.NameTooLong;
        }

        var taken = state.Accounts.Any(a => a.Id != exceptId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        return taken ? AccountError.NameTaken : null;
    }

    internal static string SlugFor(string name, IEnumerable<string> takenIds)
    {
        var slug = NotSlugChars().Replace(name.ToLowerInvariant(), "-").Trim('-');
        slug = slug.Length > MaxSlugLength ? slug[..MaxSlugLength].Trim('-') : slug;
        slug = slug.Length == 0 ? "account" : slug;
        var taken = takenIds.ToHashSet(StringComparer.Ordinal);
        if (!taken.Contains(slug))
        {
            return slug;
        }

        return Enumerable.Range(2, int.MaxValue - 2).Select(n => $"{slug}-{n}").First(candidate => !taken.Contains(candidate));
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlugChars();
}
