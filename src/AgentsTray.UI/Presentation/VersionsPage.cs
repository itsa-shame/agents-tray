using System.Globalization;
using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Services.Installations.Plans;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Versions;
using AgentsTray.UI.Text;

namespace AgentsTray.UI.Presentation;

/// <summary>Where the agent's version list stands: fetched (with when), loading, or failed.</summary>
public sealed record FeedView(AgentFeed? Feed, bool Loading, string? Error)
{
    public static readonly FeedView None = new(null, false, null);
}

/// <summary>What the versions page knows about the agent it shows, and what the user picked so far.</summary>
/// <param name="DraftInstall">The install drafted to run (null = as saved).</param>
/// <param name="DraftFreeze">The freeze drafted (null = as it is).</param>
/// <param name="SwitchInstall">The row selected for a switch (null = the tray's install).</param>
/// <param name="Target">The version picked in the select (null = the installed one).</param>
/// <param name="Plan">How an install moves to a version (the shell finds the tools).</param>
/// <param name="InstallMethods">
///     The methods an agent without installs can be installed with (
///     <see cref="InstallPlans.Methods" />), its own installer first.
/// </param>
/// <param name="InstallChoice">The method picked in the install select (null = the first).</param>
/// <param name="InstallPlan">The command a method runs, or why it cannot (the shell finds the tools).</param>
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
    Func<AgentInstall, string, SwitchPlan> Plan,
    Texts T,
    IReadOnlyList<InstallMethod>? InstallMethods = null,
    InstallMethod? InstallChoice = null,
    Func<InstallMethod, SwitchPlan>? InstallPlan = null,
    Func<AgentInstall, SwitchPlan>? UninstallPlan = null);

/// <summary>A method the install select offers.</summary>
public sealed record InstallOption(InstallMethod Method, string Text);

/// <summary>A row of the installs table.</summary>
public sealed record InstallLine(
    string Executable,
    string Method,
    string Version,
    bool IsTray,
    bool IsOnPath,
    bool IsSelected);

/// <summary>A version the select offers.</summary>
public sealed record VersionChoice(string Version, string Text);

/// <summary>Everything the page shows besides its lists (a value, so an unchanged page raises nothing).</summary>
/// <param name="CanInstall">The agent has no install and the picked method's tool is there: "Install…" can start.</param>
/// <param name="InstallHelp">The line under the install select: the command the method runs, or why it cannot.</param>
/// <param name="CanUninstall">The selected install can be removed from here: "Uninstall…" can start.</param>
/// <param name="UninstallHelp">
///     What "Uninstall…" does with the selected install: the command, the files it removes, or why
///     it cannot.
/// </param>
public sealed record VersionsPageView(
    bool HasInstalls,
    string FeedStatus,
    bool IsFeedError,
    bool CanSwitch,
    string SwitchHelp,
    bool ShowStillUpdating,
    bool FreezeChecked,
    bool CanFreeze,
    string FreezeHelp,
    string FreezePlaces,
    string UpdatesNote,
    string DriftText,
    string SwitchBackText,
    string KeepText,
    bool CanSwitchBack,
    bool CanInstall = false,
    string InstallHelp = "",
    bool CanUninstall = false,
    string UninstallHelp = "")
{
    public static readonly VersionsPageView Empty = new(false, "", false, false, "", false, false, false, "", "", "",
        "", "", "", false);

    public bool HasSwitchHelp => SwitchHelp.Length > 0;

    public bool HasInstallHelp => InstallHelp.Length > 0;

    public bool HasUninstallHelp => UninstallHelp.Length > 0;

    public bool HasFeedStatus => FeedStatus.Length > 0;

    public bool HasUpdatesNote => UpdatesNote.Length > 0;

    public bool HasDrift => DriftText.Length > 0;
}

/// <summary>The page built: rows, the versions to pick from, the picked one, the rest.</summary>
public sealed record VersionsPageModel(
    IReadOnlyList<InstallLine> Lines,
    IReadOnlyList<VersionChoice> Choices,
    string? Target,
    AgentInstall? Tray,
    AgentInstall? Selected,
    VersionsPageView View)
{
    /// <summary>The methods an agent without installs can be installed with; empty while it has one.</summary>
    public IReadOnlyList<InstallOption> InstallOptions { get; init; } = [];

    /// <summary>The method "Install…" runs (null while the agent has an install).</summary>
    public InstallMethod? InstallMethod { get; init; }
}

/// <summary>
///     The agent versions page: a table of the agent's installs (the tray's one with the radio, PATH's marked), the
///     versions the selected install can move to (the feed's, the ones on disk, the installed one), what a switch would
///     run or why it cannot, the freeze with what it writes, and a warning when a frozen agent moved on anyway.
/// </summary>
public static class VersionsPage
{
    public static VersionsPageModel Build(VersionsPageInput input)
    {
        var t = input.T;
        var installs = input.Installs;
        var saved = installs.Find(input.Saved.Install) ?? installs.Default;
        var tray = installs.Find(input.DraftInstall) ?? saved;
        var selected = installs.Find(input.SwitchInstall) ?? tray;
        var lines = installs.Installs.Select(install => new InstallLine(
                install.Executable, t.MethodName(install.Method), install.Version ?? "?", install == tray,
                installs.OnPath is { } onPath && AgentInstalls.SamePath(onPath, install.Executable),
                install == selected))
            .ToList();

        var choices = Choices(selected, input.Feed.Feed?.List, t);
        var target = choices.Any(choice => choice.Version == input.Target)
            ? input.Target
            : selected?.Version ?? choices.FirstOrDefault()?.Version;
        var (canSwitch, switchHelp) = Switch(selected, target, input.Plan, t);
        var frozen = input.DraftFreeze ?? input.Freeze.IsFrozen;
        var drift = Drift(input, tray);
        var install = installs.IsEmpty ? Install(input) : InstallPick.None;
        var (canUninstall, uninstallHelp) = Uninstall(selected, input.UninstallPlan, t);
        var view = new VersionsPageView(
            !installs.IsEmpty,
            FeedStatus(input.Feed, t),
            input.Feed.Error is not null,
            canSwitch,
            switchHelp,
            canSwitch && selected?.Updates == UpdateOwner.Agent && !frozen,
            frozen,
            input.Freeze.Places.Count > 0,
            input.Freeze.Places.Count > 0 || !installs.IsEmpty ? t.FreezeHelp(input.Agent, input.Freeze.Places) : "",
            string.Join(Environment.NewLine, input.Freeze.Places),
            UpdatesNote(tray, installs, t),
            drift.Text,
            drift.Pinned is { } pinned ? t.FormatWith(t.SwitchBack, pinned) : "",
            drift.Now is { } now ? t.FormatWith(t.KeepVersion, now) : "",
            drift.Pinned is { } back && tray is not null && input.Plan(tray, back) is not SwitchPlan.Unsupported,
            install.CanInstall,
            install.Help,
            canUninstall,
            uninstallHelp);
        return new VersionsPageModel(lines, choices, target, tray, selected, view)
            { InstallOptions = install.Options, InstallMethod = install.Method };
    }

    /// <summary>Whether the selected install can be removed, and the line saying what that runs or removes, or why it cannot.</summary>
    private static (bool CanUninstall, string Help) Uninstall(AgentInstall? install,
        Func<AgentInstall, SwitchPlan>? plan, Texts t)
    {
        if (install is null || plan is null) return (false, "");

        return plan(install) switch
        {
            SwitchPlan.Run run => (true, t.FormatWith(t.UninstallCommandHelp, run.Display)),
            SwitchPlan.RemoveFiles remove => (true, t.FormatWith(t.UninstallRemovesHelp, remove.Display)),
            SwitchPlan.Unsupported blocked => (false, t.UninstallBlockText(blocked.Reason, blocked.Tool)),
            _ => (false, "")
        };
    }

    /// <summary>
    ///     An agent without installs: the methods to install it with (its own installer marked as recommended), the picked one
    ///     (else the first), and the line under them: the command it runs in a terminal, or why it cannot.
    /// </summary>
    private static InstallPick Install(VersionsPageInput input)
    {
        if (input.InstallMethods is not { Count: > 0 } methods || input.InstallPlan is not { } plan)
            return InstallPick.None;

        var t = input.T;
        var options = methods
            .Select((method, index) => new InstallOption(method,
                index == 0 ? t.FormatWith(t.InstallRecommended, t.MethodName(method)) : t.MethodName(method)))
            .ToList();
        var picked = input.InstallChoice is { } chosen && methods.Contains(chosen) ? chosen : methods[0];
        return plan(picked) switch
        {
            SwitchPlan.Run run => new InstallPick(options, picked, true,
                t.FormatWith(t.InstallCommandHelp, run.Display)),
            SwitchPlan.Unsupported blocked => new InstallPick(options, picked, false,
                t.SwitchBlockText(blocked.Reason, blocked.Tool)),
            _ => new InstallPick(options, picked, false, "")
        };
    }

    /// <summary>
    ///     The feed's versions, the ones kept on disk and the installed one, newest first; the installed and kept ones
    ///     say so.
    /// </summary>
    private static IReadOnlyList<VersionChoice> Choices(AgentInstall? install, VersionList? feed, Texts t)
    {
        if (install is null) return [];

        var versions = (feed?.Versions ?? [])
            .Concat(install.KeptVersions)
            .Concat(install.Version is { } current ? [current] : [])
            .Select(SemanticVersion.Parse)
            .OfType<SemanticVersion>()
            .Distinct()
            .OrderDescending()
            .Select(version => version.ToString());
        return versions.Select(version => new VersionChoice(version,
            version == install.Version ? t.FormatWith(t.VersionInstalled, version)
            : install.KeptVersions.Contains(version) ? t.FormatWith(t.VersionOnDisk, version)
            : version)).ToList();
    }

    /// <summary>Whether a switch can start, and the line under the select: the command, the binary swap, or why not.</summary>
    private static (bool CanSwitch, string Help) Switch(AgentInstall? install, string? target,
        Func<AgentInstall, string, SwitchPlan> plan, Texts t)
    {
        if (install is null || target is null) return (false, "");

        var same = target == install.Version;
        return plan(install, target) switch
        {
            SwitchPlan.Unsupported blocked => (false, t.SwitchBlockText(blocked.Reason, blocked.Tool)),
            _ when same => (false, ""),
            SwitchPlan.Run run => (true, t.FormatWith(t.SwitchCommandHelp, run.Display)),
            SwitchPlan.ReplaceAgy replace => (true, t.FormatWith(t.SwitchAgyHelp, replace.Executable)),
            _ => (false, "")
        };
    }

    private static string FeedStatus(FeedView feed, Texts t)
    {
        if (feed.Loading) return t.FeedLoading;

        if (feed.Error is { } error) return t.FormatWith(t.FeedError, error);

        if (feed.Feed is not { } fetched) return "";

        var parts = new List<string>();
        if (fetched.List.Latest is { } latest) parts.Add(t.FormatWith(t.FeedLatest, latest));

        if (fetched.List.Stable is { } stable) parts.Add(t.FormatWith(t.FeedStable, stable));

        parts.Add(t.FormatWith(t.FeedChecked,
            fetched.FetchedAt.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)));
        return string.Join(" · ", parts);
    }

    /// <summary>Who updates the tray's install when nobody freezes it, and the Codex daemon that updates itself.</summary>
    private static string UpdatesNote(AgentInstall? tray, AgentInstalls installs, Texts t)
    {
        var notes = new List<string>();
        if (tray?.Updates == UpdateOwner.PackageManager)
            notes.Add(t.FormatWith(t.UpdatedByPackageManager, t.MethodName(tray.Method)));
        else if (tray?.Updates == UpdateOwner.User) notes.Add(t.UpdatedByUser);

        if (installs.DaemonVersion is { } daemon) notes.Add(t.FormatWith(t.CodexDaemon, daemon));

        return string.Join(" ", notes);
    }

    /// <summary>A frozen agent whose tray install is not at the version it was frozen at.</summary>
    private static (string Text, string? Pinned, string? Now) Drift(VersionsPageInput input, AgentInstall? tray)
    {
        if (!input.Freeze.IsFrozen || input.Saved.Pinned is not { } pinned || tray?.Version is not { } now ||
            now == pinned) return ("", null, null);

        return (input.T.FormatWith(input.T.FrozenDrift, pinned, now), pinned, now);
    }

    private sealed record InstallPick(
        IReadOnlyList<InstallOption> Options,
        InstallMethod? Method,
        bool CanInstall,
        string Help)
    {
        public static readonly InstallPick None = new([], null, false, "");
    }
}