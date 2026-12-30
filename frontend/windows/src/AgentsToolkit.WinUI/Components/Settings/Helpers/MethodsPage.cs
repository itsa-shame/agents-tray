using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>
///     What Settings › Launch › Method shows: a select of the subscriptions ("All subscriptions" first: the default
///     method), the table of the methods found with the picked one's choice checked, and which chosen IDE still lacks the
///     tray's plugin (saving waits for it).
/// </summary>
public static class MethodsPage
{
    /// <summary>The select's "All subscriptions": the table then sets the default method.</summary>
    public const string AllScope = "";

    /// <summary>The row of a subscription's table that follows the default ("Default (…)"): not an app's code.</summary>
    public const string InheritRowId = "default";

    /// <summary>"All subscriptions", then each subscription as <c>Agent · Name</c> under its key.</summary>
    public static IReadOnlyList<SelectOption> ScopeOptions(IReadOnlyList<AccountRow> tiles, Texts t)
    {
        return
        [
            new SelectOption(AllScope, t.MethodScopeAll),
            .. tiles.Select(tile => new SelectOption(KeyOf(tile.Agent, tile.Key),
                $"{AgentKinds.DisplayName(tile.Agent)} · {tile.ListName}"))
        ];
    }

    /// <summary>
    ///     The table of <paramref name="scope" />: for all subscriptions the apps, the default checked (the system's
    ///     terminal while none is chosen); for a subscription "Default (…)" first, checked while it has no method of its
    ///     own, then the apps, then its choice of an app this computer lacks. <paramref name="installing" /> are being
    ///     installed, <paramref name="notes" /> say what the last install did.
    /// </summary>
    public static IReadOnlyList<LaunchMethodRow> Rows(LaunchAppsSnapshot apps, LaunchMethods methods, string scope,
        Texts t, IReadOnlySet<string> installing, IReadOnlyDictionary<string, string> notes, ICommand choose,
        ICommand install)
    {
        LaunchMethodRow AppRow(LaunchApp app, bool isChecked)
        {
            var tag = app.Id == apps.SystemId ? t.MethodSystemTag : "";
            var detail = string.Join(" · ", new[] { tag, app.Version ?? "", app.Path }.Where(part => part.Length > 0));
            var showInstall = app.IsIde && app.Helper is LaunchHelperState.Missing or LaunchHelperState.Outdated;
            var isInstalling = installing.Contains(app.Id);
            var restart = app.RestartPending == true;
            var installText = isInstalling ? t.InstallingPlugin
                : app.Helper == LaunchHelperState.Outdated ? t.UpdatePlugin : t.InstallPlugin;
            return new LaunchMethodRow(app.Id, app, t.AppName(app), tag, app.Version ?? "", detail, isChecked, false,
                t.HelperStateText(app.Helper), showInstall, installText, isInstalling,
                notes.GetValueOrDefault(app.Id, ""), restart ? t.RestartNeeded : "",
                restart ? Texts.Fill(t.PluginRestartNote, app.Name) : "", choose, install);
        }

        LaunchMethodRow PlainRow(string id, string name, bool isChecked)
        {
            return new LaunchMethodRow(id, null, name, "", "", "", isChecked, true, "", false, "", false, "", "", "",
                choose, install);
        }

        if (ParseKey(scope) is not var (agent, accountId))
        {
            var chosen = apps.Resolve(methods.DefaultId);
            return apps.Apps.Select(app => AppRow(app, app.Id == chosen)).ToList();
        }

        var own = methods.ChoiceOf(agent, accountId);
        var rows = new List<LaunchMethodRow>
        {
            PlainRow(InheritRowId, t.MethodDefault(t.AppName(apps, apps.Resolve(methods.DefaultId))), own is null)
        };
        rows.AddRange(apps.Apps.Select(app => AppRow(app, app.Id == own)));
        if (own is not null && apps.Find(own) is null) rows.Add(PlainRow(own, own, true));
        return rows;
    }

    /// <summary>
    ///     The IDE a save would leave without the plugin: the default or a subscription's method that is an IDE whose plugin
    ///     is missing; null when nothing blocks (or the apps are not known yet).
    /// </summary>
    public static LaunchApp? BlockedBy(LaunchAppsSnapshot? apps, LaunchMethods methods)
    {
        if (apps is null) return null;

        return new[] { methods.DefaultId }.Concat(methods.Choices.Select(choice => choice.AppId))
            .OfType<string>()
            .Distinct()
            .Select(apps.Find)
            .FirstOrDefault(app => app is { IsIde: true, Helper: LaunchHelperState.Missing });
    }

    /// <summary>A subscription's key in the select: the agent's code and its id (<c>claude:work</c>).</summary>
    public static string KeyOf(AgentKind agent, string accountId)
    {
        return AgentKinds.Code(agent) + ":" + accountId;
    }

    /// <summary>The subscription a select value names; null for "All subscriptions" or anything else.</summary>
    public static (AgentKind Agent, string AccountId)? ParseKey(string value)
    {
        var colon = value.IndexOf(':');
        if (colon <= 0 || colon == value.Length - 1 || AgentKinds.Parse(value[..colon]) is not { } agent) return null;

        return (agent, value[(colon + 1)..]);
    }

    /// <summary>An app in a menu or a select: its name, and "(plugin needed)" for an IDE that lacks the plugin.</summary>
    public static string OptionText(LaunchApp app, Texts t)
    {
        return app is { IsIde: true, Helper: LaunchHelperState.Missing }
            ? Texts.Fill(t.MethodPluginNeeded, t.AppName(app))
            : t.AppName(app);
    }
}
