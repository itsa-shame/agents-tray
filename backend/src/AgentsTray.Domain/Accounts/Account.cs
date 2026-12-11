using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Accounts;

/// <summary>
///     A subscription of Claude, Codex or Antigravity. Claude's main one is Claude Code's own login
///     (~/.claude); its others are long-lived tokens from <c>claude setup-token</c>, stored encrypted. The
///     main Codex and Antigravity ones are their CLI's own login and folder (CODEX_HOME or ~/.codex;
///     ~/.gemini); their others each have a folder of their own in the app's data folder
///     (<c>AppPaths.FolderFor</c>) and no token.
/// </summary>
public sealed record Account(string Id, string Name, bool IsMain, string? ProtectedToken, DateTimeOffset CreatedAt)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>
    ///     The machine the subscription belongs to (a server has subscriptions of its own); null = this computer, whose
    ///     subscriptions are the stored ones.
    /// </summary>
    public string? MachineId { get; init; }

    /// <summary>How a setting names it across machines (<see cref="SubscriptionKeys" />): its id on this computer.</summary>
    public string Key => SubscriptionKeys.Of(MachineId, Id);

    public bool IsLocal => Config.Machines.MachineIds.IsLocal(MachineId);

    public const string DefaultMainName = "Main";

    /// <summary>The longest name a subscription may have (the card's tiles and menus show it whole).</summary>
    public const int MaxNameLength = 32;

    private const int MinTokenLength = 30;
    private const int MaxTokenLength = 512;
    private const string TokenPrefix = "sk-ant-";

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

    /// <summary>Whether a token looks like one from <c>claude setup-token</c>: its prefix, a sane length, printable ASCII.</summary>
    public static bool IsValidToken(string token)
    {
        return token.StartsWith(TokenPrefix, StringComparison.Ordinal)
               && token.Length is >= MinTokenLength and <= MaxTokenLength
               && token.All(c => c is > ' ' and < '\u007f');
    }
}