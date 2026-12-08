using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Rows;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.Helpers;

/// <summary>
///     What Settings › Launch › Method shows: the apps found (the default one checked), each subscription's choice, and
///     which chosen IDE still lacks the tray's plugin (saving waits for it).
/// </summary>
public static class MethodsPage
{
    /// <summary>A subscription's choice that follows the default.</summary>
    public const string InheritOption = "";

    /// <summary>
    ///     Between a subscription's key and its choice in a select's value (<c>claude:work|vscode</c>): printable, as the
    ///     value goes into the option row's AutomationId; neither a code nor a subscription id holds it.
    /// </summary>
    public const char ChoiceSeparator = '|';

    /// <summary>The apps as radio rows; <paramref name="installing" /> are being installed, <paramref name="notes" /> say what the last install did.</summary>
    public static IReadOnlyList<LaunchMethodRow> Rows(LaunchAppsSnapshot apps, LaunchMethods methods, Texts t,
        IReadOnlySet<string> installing, IReadOnlyDictionary<string, string> notes, ICommand choose, ICommand install)
    {
        var chosen = apps.Resolve(methods.DefaultId);
        return apps.Apps.Select(app =>
        {
            var parts = new List<string>();
            if (app.Id == apps.SystemId) parts.Add(t.MethodSystemTag);
            if (app.Version is { Length: > 0 } version) parts.Add(version);
            parts.Add(app.Path);
            var showInstall = app.IsIde && app.Helper is LaunchHelperState.Missing or LaunchHelperState.Outdated;
            return new LaunchMethodRow(app, t.AppName(app), string.Join(" · ", parts), app.Id == chosen,
                t.HelperStateText(app.Helper), showInstall,
                installing.Contains(app.Id) ? t.InstallingPlugin
                : app.Helper == LaunchHelperState.Outdated ? t.UpdatePlugin : t.InstallPlugin,
                installing.Contains(app.Id), notes.GetValueOrDefault(app.Id, ""), choose, install);
        }).ToList();
    }

    /// <summary>
    ///     Each subscription with a select: the default (named) or one of the apps; an IDE without the plugin says so. A
    ///     choice of an app this machine lacks stays listed under its code, so the select shows it.
    /// </summary>
    public static IReadOnlyList<SubscriptionMethodRow> SubscriptionRows(IReadOnlyList<AccountRow> tiles,
        LaunchAppsSnapshot apps, LaunchMethods methods, Texts t, ICommand choose)
    {
        var defaultText = t.MethodDefault(t.AppName(apps, apps.Resolve(methods.DefaultId)));
        return tiles.Select(tile =>
        {
            var key = KeyOf(tile.Agent, tile.Id);
            var choice = methods.ChoiceOf(tile.Agent, tile.Id);
            string Value(string option)
            {
                return key + ChoiceSeparator + option;
            }

            var options = new List<SelectOption> { new(Value(InheritOption), defaultText) };
            options.AddRange(apps.Apps.Select(app => new SelectOption(Value(app.Id), OptionText(app, t))));
            if (choice is not null && apps.Find(choice) is null) options.Add(new SelectOption(Value(choice), choice));

            return new SubscriptionMethodRow(key, $"{AgentKinds.DisplayName(tile.Agent)} · {tile.Name}", options,
                Value(choice ?? InheritOption), choose);
        }).ToList();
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

    /// <summary>A subscription's key in a select's value: the agent's code and its id.</summary>
    public static string KeyOf(AgentKind agent, string accountId)
    {
        return AgentKinds.Code(agent) + ":" + accountId;
    }

    /// <summary>The subscription and its choice in a select's value; null when it is not one.</summary>
    public static (AgentKind Agent, string AccountId, string? AppId)? ParseChoice(string value)
    {
        var at = value.IndexOf(ChoiceSeparator);
        var colon = value.IndexOf(':');
        if (at <= 0 || colon <= 0 || colon > at || AgentKinds.Parse(value[..colon]) is not { } agent) return null;

        var choice = value[(at + 1)..];
        return (agent, value[(colon + 1)..at], choice == InheritOption ? null : choice);
    }

    /// <summary>An app in a menu or a select: its name, and "(plugin needed)" for an IDE that lacks the plugin.</summary>
    public static string OptionText(LaunchApp app, Texts t)
    {
        return app is { IsIde: true, Helper: LaunchHelperState.Missing }
            ? Texts.Fill(t.MethodPluginNeeded, t.AppName(app))
            : t.AppName(app);
    }
}
