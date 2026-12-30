using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Card.Models;

/// <summary>
///     A subscription of Claude, Codex or Antigravity: a tile of the card. "New agent"
///     starts the selected tile's agent (<see cref="NewAgentRequest" />).
/// </summary>
/// <param name="IsDefault">
///     The default: its agent is the default agent (the tray menu's "New agent") and its subscription
///     that agent's default one (for Claude also "Resume").
/// </param>
public sealed record AccountRow(
    string Id,
    string Name,
    string Plan,
    bool IsDefault,
    bool CanRemove,
    ValueList<LimitRow> Limits,
    string? NoDataText,
    string UpdatedText)
{
    private const string Separator = " · ";

    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>A folder of its own (<see cref="Domain.Accounts.Account.HasFolder" />): its removal asks about the folder.</summary>
    public bool HasFolder { get; init; }

    /// <summary>Its agent's master on its machine (<see cref="Domain.Accounts.Account.IsMaster" />).</summary>
    public bool IsMaster { get; init; }

    /// <summary>Connected to the shared memory (<see cref="Domain.Accounts.Account.SharedMemory" />).</summary>
    public bool SharedMemory { get; init; } = true;

    /// <summary>Connected to the shared toolkit (<see cref="Domain.Accounts.Account.SharedToolkit" />).</summary>
    public bool SharedToolkit { get; init; } = true;

    /// <summary>The machine of the subscription; null = this computer. Calls about it name it.</summary>
    public string? MachineId { get; init; }

    /// <summary>
    ///     A server's main Codex or Antigravity subscription whose agent that server's scan does not list as signed in:
    ///     "New agent" runs the agent's own sign-in there (Codex's device sign-in through <c>ssh -t</c>), since its
    ///     browser sign-in cannot reach the server (<see cref="Helpers.CardRows.SignsInFirst" />).
    /// </summary>
    public bool SignInFirst { get; init; }

    /// <summary>
    ///     The subscription across machines (<see cref="SubscriptionKeys" />: its id on this computer): what the card keys
    ///     the tile, its look, its selection and its launch method by.
    /// </summary>
    public string Key => SubscriptionKeys.Of(MachineId, Id);

    public bool IsLocal => MachineIds.IsLocal(MachineId);

    public bool IsServer => !IsLocal;

    /// <summary>A server's name (the tile's machine mark, its tooltip, the launch line); empty for this computer.</summary>
    public string MachineName { get; init; } = "";

    /// <summary>
    ///     The machine can be reached now: this computer, or a connected server. A server's tile that is not is drawn
    ///     faint and "New agent" waits for it (<see cref="UnavailableText" /> says why).
    /// </summary>
    public bool IsAvailable { get; init; } = true;

    /// <summary>"build box is not connected: unreachable"; empty while it is available.</summary>
    public string UnavailableText { get; init; } = "";

    /// <summary>The name the settings' lists show: a server's with its machine, "Main (build box)".</summary>
    public string ListName => MachineName.Length > 0 ? $"{Name} ({MachineName})" : Name;

    /// <summary>"Runs on build box" in the tooltip; empty for this computer.</summary>
    public string MachineTip { get; init; } = "";

    /// <summary>The plan alone ("Max 5x", "token", "Plus"), without the agent <see cref="Plan" /> may carry.</summary>
    public string PlanName { get; init; } = "";

    /// <summary>
    ///     The launch configuration a launch on this subscription uses ("" = none): its own choice, else the agent's
    ///     default.
    /// </summary>
    public string ConfigName { get; init; } = "";

    /// <summary>The tooltip's line naming the configuration ("Configuration: Plan"); "" without one.</summary>
    public string ConfigTip { get; init; } = "";

    public bool HasConfig => ConfigName.Length > 0;

    /// <summary>
    ///     The app a launch on this subscription opens (its own method, else the default, else the system's terminal):
    ///     the tile's corner shows its icon; null until the apps are known, or when the chosen app is gone.
    /// </summary>
    public LaunchApp? LaunchApp { get; init; }

    /// <summary>The tooltip's line naming the launch method ("Starts in: Rider 2026.3"); "" while it is not known.</summary>
    public string LaunchTip { get; init; } = "";

    /// <summary>
    ///     What "New agent" starts with this tile selected: "Claude · Work", "Codex · Main", with the configuration after it
    ///     when there is one ("Claude · Work · Plan").
    /// </summary>
    public string LaunchName =>
        AgentKinds.DisplayName(Agent) + Separator + Name + (HasConfig ? Separator + ConfigName : "") +
        (MachineName.Length > 0 ? Separator + MachineName : "");

    public LimitRow? FiveHour =>
        Limits.FirstOrDefault(limit => limit.Group is null && limit.Window == LimitWindow.FiveHour);

    public LimitRow? Weekly =>
        Limits.FirstOrDefault(limit => limit.Group is null && limit.Window == LimitWindow.Weekly);

    /// <summary>
    ///     The windows by model pool, in order, each with its place in a two-column grid (Antigravity's pools sit side by
    ///     side, so its details are about as tall as one pool's and the card wastes no height on the others).
    /// </summary>
    public IReadOnlyList<LimitGroup> LimitGroups => Limits
        .GroupBy(limit => limit.Group)
        .Select((group, index) => new LimitGroup(group.Key, new ValueList<LimitRow>(group.ToList()))
            { Column = index % 2, GridRow = index / 2 })
        .ToList();

    /// <summary>More than one named pool: the details show them as columns.</summary>
    public bool HasPools => Limits.Any(limit => limit.Group is not null) && LimitGroups.Count > 1;

    public bool HasOnePool => !HasPools;

    /// <summary>The outer ring: the busiest 5-hour window, of any model pool.</summary>
    public LimitRow? FiveHourRing => Busiest(LimitWindow.FiveHour);

    /// <summary>The inner ring: the busiest weekly window of any model pool, else the monthly one (Codex's free plan).</summary>
    public LimitRow? LongRing => Busiest(LimitWindow.Weekly) ?? Busiest(LimitWindow.Monthly);

    /// <summary>The tile's tooltip: name and plan, then what both rings show.</summary>
    public string Tooltip
    {
        get
        {
            var title = HasPlan ? Name + Separator + Plan : Name;
            var rings = string.Join(Separator, new[] { FiveHourRing, LongRing }.OfType<LimitRow>()
                .Select(ring =>
                    ring.Group is null
                        ? $"{ring.Label} {ring.PercentText}"
                        : $"{ring.Label} {ring.PercentText} ({ring.Group})"));
            var tip = rings.Length > 0 ? title + "\n" + rings : title;
            tip = MachineTip.Length > 0 ? tip + "\n" + MachineTip : tip;
            tip = UnavailableText.Length > 0 ? tip + "\n" + UnavailableText : tip;
            tip = ConfigTip.Length > 0 ? tip + "\n" + ConfigTip : tip;
            return LaunchTip.Length > 0 ? tip + "\n" + LaunchTip : tip;
        }
    }

    public bool HasNoData => NoDataText is not null;

    public bool HasUpdated => UpdatedText.Length > 0;

    public bool HasPlan => Plan.Length > 0;

    /// <summary>"New agent" with this tile selected: its agent, on this subscription; its sign-in first where it needs one.</summary>
    public LaunchRequest NewAgentRequest(string folder)
    {
        return new LaunchRequest(folder, Id, null, Agent, SignInFirst) { MachineId = MachineId };
    }

    private LimitRow? Busiest(LimitWindow window)
    {
        return Limits.Where(limit => limit.Window == window).MaxBy(limit => limit.Percent);
    }
}