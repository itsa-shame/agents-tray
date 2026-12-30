using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Accounts;

/// <summary>
///     A subscription of Claude, Codex or Antigravity. The main one of each agent is its CLI's own login and folder
///     (~/.claude or CLAUDE_CONFIG_DIR; CODEX_HOME or ~/.codex; ~/.gemini). The others each have a folder of their own in
///     the app's data folder (<c>AppPaths.FolderFor</c>, <see cref="HasFolder" />), where their login, settings and
///     sessions live. One subscription of each agent on each machine is its master (<see cref="IsMaster" />).
/// </summary>
public sealed record Account(string Id, string Name, bool IsMain, DateTimeOffset CreatedAt)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>
    ///     The subscription a new one of its agent copies its folder's items from, and the sync buttons compare with:
    ///     one per agent on each machine (<see cref="AccountsState.MasterOf" />).
    /// </summary>
    public bool IsMaster { get; init; }

    /// <summary>
    ///     Connected to the shared memory (docs/shared-memory/PLAN.md, decision 4): while shared memory is enabled on its
    ///     machine, the tray keeps the store's MCP entry and hooks in its folder. On for every subscription until it is
    ///     switched off.
    /// </summary>
    public bool SharedMemory { get; init; } = true;

    /// <summary>
    ///     Connected to the shared toolkit (docs/shared-toolkit/PLAN.md, U4): while the toolkit is enabled, the folder's
    ///     skills, rules, agents and MCP servers are kept in step with the other connected folders. On for every
    ///     subscription until it is switched off.
    /// </summary>
    public bool SharedToolkit { get; init; } = true;

    /// <summary>A folder of its own in the app's data folder: every subscription besides the main one.</summary>
    public bool HasFolder => !IsMain;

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

    /// <summary>Claude's main subscription, the master until another one is made the master.</summary>
    public static Account Main(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.MainId, DefaultMainName, true, createdAt) { IsMaster = true };
    }

    public static Account CodexMain(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.CodexMainId, DefaultMainName, true, createdAt)
            { Agent = AgentKind.Codex, IsMaster = true };
    }

    public static Account AntigravityMain(DateTimeOffset createdAt)
    {
        return new Account(AccountsState.AntigravityMainId, DefaultMainName, true, createdAt)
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
}
