using System.Text.RegularExpressions;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Accounts;

/// <summary>Changes to the subscription list. Every operation returns a new state.</summary>
public static partial class AccountOps
{
    public const int MaxNameLength = 32;
    private const int MaxSlugLength = 30;
    private const int MinTokenLength = 30;
    private const int MaxTokenLength = 512;
    private const string TokenPrefix = "sk-ant-";

    /// <summary>
    ///     Ids a new subscription never gets: the main accounts' and the agents' login rows (usage and the
    ///     default are keyed by id across agents), and "claude" for symmetry.
    /// </summary>
    public static readonly IReadOnlySet<string> ReservedIds = new HashSet<string>(StringComparer.Ordinal)
    {
        AccountsState.MainId, AccountsState.CodexMainId, AgentKinds.LoginId(AgentKind.Antigravity),
        AgentKinds.Code(AgentKind.Claude)
    };

    /// <summary>A Claude subscription from a <c>claude setup-token</c> token.</summary>
    public static OpResult<AccountsState> Add(
        AccountsState state, string name, string token, ITokenProtector protector, DateTimeOffset now)
    {
        var cleanName = name.Trim();
        if (ValidateName(state, AgentKind.Claude, cleanName, null) is { } nameError)
            return OpResult<AccountsState>.Fail(nameError);

        var cleanToken = token.Trim();
        if (!IsValidToken(cleanToken)) return OpResult<AccountsState>.Fail(AccountError.TokenInvalid);

        var account = new Account(NewId(state, cleanName), cleanName, false, protector.Protect(cleanToken), now);
        return OpResult<AccountsState>.Ok(state with { Accounts = [.. state.Accounts, account] });
    }

    /// <summary>
    ///     A Codex subscription: a name only, the login lives in its own Codex folder. It is the new state's last
    ///     account.
    /// </summary>
    public static OpResult<AccountsState> AddCodex(AccountsState state, string name, DateTimeOffset now)
    {
        return AddWithFolder(state, AgentKind.Codex, name, now);
    }

    /// <summary>
    ///     An Antigravity subscription: a name only, the login lives in its own folder. It is the new state's last
    ///     account.
    /// </summary>
    public static OpResult<AccountsState> AddAntigravity(AccountsState state, string name, DateTimeOffset now)
    {
        return AddWithFolder(state, AgentKind.Antigravity, name, now);
    }

    /// <summary>
    ///     A subscription of an agent whose other subscriptions live in folders of their own (
    ///     <see cref="AgentKinds.HasFolders" />).
    /// </summary>
    public static OpResult<AccountsState> AddWithFolder(AccountsState state, AgentKind agent, string name,
        DateTimeOffset now)
    {
        if (!AgentKinds.HasFolders(agent))
            throw new ArgumentException($"{AgentKinds.DisplayName(agent)} subscriptions are not folders.",
                nameof(agent));

        var cleanName = name.Trim();
        if (ValidateName(state, agent, cleanName, null) is { } nameError)
            return OpResult<AccountsState>.Fail(nameError);

        var account = new Account(NewId(state, cleanName), cleanName, false, null, now) { Agent = agent };
        return OpResult<AccountsState>.Ok(state with { Accounts = [.. state.Accounts, account] });
    }

    public static OpResult<AccountsState> Remove(AccountsState state, string id)
    {
        var account = state.Find(id);
        if (account is null) return OpResult<AccountsState>.Fail(AccountError.NotFound);

        if (account.IsMain) return OpResult<AccountsState>.Fail(AccountError.MainImmutable);

        return OpResult<AccountsState>.Ok(state with
        {
            Accounts = state.Accounts.Where(a => a.Id != id).ToList(),
            DefaultAccountId = state.DefaultAccountId == id ? AccountsState.MainId : state.DefaultAccountId,
            DefaultCodexAccountId = state.DefaultCodexAccountId == id
                ? AccountsState.CodexMainId
                : state.DefaultCodexAccountId,
            DefaultAntigravityAccountId = state.DefaultAntigravityAccountId == id
                ? AccountsState.AntigravityMainId
                : state.DefaultAntigravityAccountId
        });
    }

    public static OpResult<AccountsState> Rename(AccountsState state, string id, string newName)
    {
        if (state.Find(id) is not { } account) return OpResult<AccountsState>.Fail(AccountError.NotFound);

        var cleanName = newName.Trim();
        if (ValidateName(state, account.Agent, cleanName, id) is { } error) return OpResult<AccountsState>.Fail(error);

        return OpResult<AccountsState>.Ok(state with
        {
            Accounts = state.Accounts.Select(a => a.Id == id ? a with { Name = cleanName } : a).ToList()
        });
    }

    /// <summary>Makes the account the default of its agent.</summary>
    public static OpResult<AccountsState> SetDefault(AccountsState state, string id)
    {
        return state.Find(id) switch
        {
            null => OpResult<AccountsState>.Fail(AccountError.NotFound),
            { Agent: AgentKind.Codex } => OpResult<AccountsState>.Ok(state with { DefaultCodexAccountId = id }),
            { Agent: AgentKind.Antigravity } => OpResult<AccountsState>.Ok(state with
            {
                DefaultAntigravityAccountId = id
            }),
            _ => OpResult<AccountsState>.Ok(state with { DefaultAccountId = id })
        };
    }

    public static bool IsValidToken(string token)
    {
        return token.StartsWith(TokenPrefix, StringComparison.Ordinal)
               && token.Length is >= MinTokenLength and <= MaxTokenLength
               && token.All(c => c is > ' ' and < '\u007f');
    }

    /// <summary>Names are unique within an agent: "Work" may be a Claude and a Codex subscription at once.</summary>
    internal static AccountError? ValidateName(AccountsState state, AgentKind agent, string name, string? exceptId)
    {
        if (name.Length == 0) return AccountError.NameRequired;

        if (name.Length > MaxNameLength) return AccountError.NameTooLong;

        var taken = state.Accounts.Any(a =>
            a.Agent == agent && a.Id != exceptId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        return taken ? AccountError.NameTaken : null;
    }

    private static string NewId(AccountsState state, string name)
    {
        return SlugFor(name, state.Accounts.Select(account => account.Id));
    }

    /// <summary>An id made from the name (lower-case letters, digits and dashes), unique among <paramref name="takenIds" />.</summary>
    public static string SlugFor(string name, IEnumerable<string> takenIds)
    {
        var slug = NotSlugChars().Replace(name.ToLowerInvariant(), "-").Trim('-');
        slug = slug.Length > MaxSlugLength ? slug[..MaxSlugLength].Trim('-') : slug;
        slug = slug.Length == 0 ? "account" : slug;
        var taken = takenIds.Concat(ReservedIds).ToHashSet(StringComparer.Ordinal);
        if (!taken.Contains(slug)) return slug;

        return Enumerable.Range(2, int.MaxValue - 2).Select(n => $"{slug}-{n}")
            .First(candidate => !taken.Contains(candidate));
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlugChars();
}