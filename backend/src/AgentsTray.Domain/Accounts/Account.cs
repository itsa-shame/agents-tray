using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Accounts;

/// <summary>
///     A subscription of Claude, Codex or Antigravity. The main one of each agent is its CLI's own login and folder
///     (~/.claude or CLAUDE_CONFIG_DIR; CODEX_HOME or ~/.codex; ~/.gemini). The others each have a folder of their own in
///     the app's data folder (<c>AppPaths.FolderFor</c>) and no token (<see cref="HasFolder" />), except a Claude
///     subscription that is a long-lived token from <c>claude setup-token</c>, stored encrypted, which runs on the main
///     folder. One subscription of each agent on each machine is its master (<see cref="IsMaster" />).
/// </summary>
public sealed record Account(string Id, string Name, bool IsMain, string? ProtectedToken, DateTimeOffset CreatedAt)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>
    ///     The subscription a new one of its agent copies its folder's items from, and the sync buttons compare with:
    ///     one per agent on each machine (<see cref="AccountsState.MasterOf" />). A subscription without a folder of its own
    ///     (a Claude token) is never the master.
    /// </summary>
    public bool IsMaster { get; init; }

    /// <summary>
    ///     A Claude setup-token subscription whose token was left out (<see cref="WithoutToken" />: what clients and
    ///     other machines get), so it is still told from a folder.
    /// </summary>
    public bool IsToken { get; init; }

    /// <summary>A Claude setup-token subscription: its token is here, or was left out (<see cref="IsToken" />).</summary>
    public bool HasToken => ProtectedToken is not null || IsToken;

    /// <summary>
    ///     A folder of its own in the app's data folder: a subscription besides the main one, but for a Claude token. Its
    ///     login, settings and sessions live there.
    /// </summary>
    public bool HasFolder => !IsMain && (Agent != AgentKind.Claude || !HasToken);

    /// <summary>Its own folder or the agent's: what a master can be (not a Claude token, which runs on the main folder).</summary>
    public bool CanBeMaster => IsMain || HasFolder;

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

    /// <summary>
    ///     The subscription without its protected token, as the backend publishes it and a server's backend answers:
    ///     a token subscription stays marked as one (<see cref="IsToken" />).
    /// </summary>
    public Account WithoutToken()
    {
        return this with { ProtectedToken = null, IsToken = HasToken };
    }

    /// <summary>Claude's main subscription, the master until another one is made the master.</summary>
    public static Account Main(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.MainId, DefaultMainName, true, null, createdAt) { IsMaster = true };
    }

    public static Account CodexMain(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.CodexMainId, DefaultMainName, true, null, createdAt)
            { Agent = AgentKind.Codex, IsMaster = true };
    }

    public static Account AntigravityMain(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.AntigravityMainId, DefaultMainName, true, null, createdAt)
            { Agent = AgentKind.Antigravity, IsMaster = true };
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