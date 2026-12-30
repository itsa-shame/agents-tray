using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>What the versions page knows about the agent it shows, and what the user picked so far.</summary>
/// <param name="DraftInstall">The install drafted to run (null = as saved).</param>
/// <param name="DraftFreeze">The freeze drafted (null = as it is).</param>
/// <param name="SwitchInstall">The row selected for a switch (null = the tray's install).</param>
/// <param name="Target">The version picked in the select (null = the installed one).</param>
/// <param name="Plan">
///     How an install moves to a version, as the backend planned it; null while the plan is on its way (the page is built
///     again when it arrives).
/// </param>
/// <param name="InstallMethods">
///     The methods an agent without installs can be installed with (the backend says; null until it did), its own
///     installer first.
/// </param>
/// <param name="InstallChoice">The method picked in the install select (null = the first).</param>
/// <param name="InstallPlan">The command a method runs, or why it cannot; null while it is planned.</param>
public sealed record VersionsPageInput(
    AgentKind Agent,
    AgentInstalls Installs,
    FreezeState Freeze,
    AgentVersionPref Saved,
    string? DraftInstall,
    bool? DraftFreeze,
    string? SwitchInstall,
    string? Target,
    FeedView Feed,
    Func<AgentInstall, string, SwitchPlan?> Plan,
    Texts T,
    IReadOnlyList<InstallMethod>? InstallMethods = null,
    InstallMethod? InstallChoice = null,
    Func<InstallMethod, SwitchPlan?>? InstallPlan = null,
    Func<AgentInstall, SwitchPlan?>? UninstallPlan = null);