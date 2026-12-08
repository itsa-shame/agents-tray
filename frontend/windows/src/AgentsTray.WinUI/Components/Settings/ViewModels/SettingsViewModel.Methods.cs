using System.Windows.Input;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Common.Mvvm;
using AgentsTray.WinUI.Components.Settings.Helpers;
using AgentsTray.WinUI.Components.Settings.ViewModels.Rows;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     Settings › Launch › Method: the apps agents can start in (asked of the backend when the page shows), the default
///     one and each subscription's own, drafted like the other choices. An IDE needs the tray's plugin: "Install Plugin"
///     installs it, and OK / Apply wait while a chosen IDE lacks it.
/// </summary>
public sealed partial class SettingsViewModel
{
    public IReadOnlyList<LaunchMethodRow> MethodRows
    {
        get => _methodRows;
        private set => SetList(ref _methodRows, value);
    }

    public IReadOnlyList<SubscriptionMethodRow> SubscriptionMethodRows
    {
        get => _subscriptionMethodRows;
        private set => SetList(ref _subscriptionMethodRows, value);
    }

    public bool HasSubscriptionMethodRows => SubscriptionMethodRows.Count > 0;

    /// <summary>The apps are not known yet: the page says it is looking.</summary>
    public bool IsSearchingApps => _launchApps is null;

    /// <summary>The chosen IDE that lacks the plugin, when one blocks saving (only a drafted change of the methods does).</summary>
    public LaunchApp? MethodBlockedBy => _draft.Methods is null ? null : MethodsPage.BlockedBy(_launchApps, ShownMethods);

    public bool IsMethodBlocked => MethodBlockedBy is not null;

    public string MethodBlockedText =>
        MethodBlockedBy is { } app ? Texts.Fill(T.MethodSaveBlocked, T.AppName(app)) : "";

    /// <summary>The apps the card and its menus know (the settings' last answer, or the card's own).</summary>
    public LaunchAppsSnapshot? LaunchApps => _launchApps;

    private ICommand ChooseDefaultMethodCommand => _chooseDefaultMethod ??= new RelayCommand<string>(id =>
        ChangeMethods(ShownMethods.WithDefault(_launchApps is { } apps && id == apps.SystemId ? null : id)));

    private ICommand ChooseSubscriptionMethodCommand => _chooseSubscriptionMethod ??= new RelayCommand<string>(value =>
    {
        if (MethodsPage.ParseChoice(value) is var (agent, accountId, appId))
            ChangeMethods(ShownMethods.WithSubscription(agent, accountId, appId));
    });

    private ICommand InstallHelperCommand => _installHelper ??= new RelayCommand<string>(id => _ = InstallHelperAsync(id));

    /// <summary>The methods the page shows: the drafted ones, else the saved ones.</summary>
    private LaunchMethods ShownMethods => _draft.Methods ?? _config?.LaunchMethods ?? LaunchMethods.None;

    private ICommand? _chooseDefaultMethod;
    private ICommand? _chooseSubscriptionMethod;
    private ICommand? _installHelper;
    private LaunchAppsSnapshot? _launchApps;
    private bool _loadingApps;
    private IReadOnlySet<string> _installing = new HashSet<string>();
    private IReadOnlyDictionary<string, string> _installNotes = new Dictionary<string, string>();
    private IReadOnlyList<LaunchMethodRow> _methodRows = [];
    private IReadOnlyList<SubscriptionMethodRow> _subscriptionMethodRows = [];

    /// <summary>Raised when the apps change (the card's tiles show their icons).</summary>
    public event EventHandler? LaunchAppsChanged;

    /// <summary>The apps from the backend (<paramref name="fresh" />: a new scan, as when the page opens or a plugin went in).</summary>
    private void RefreshLaunchApps(bool fresh)
    {
        if (_loadingApps) return;

        _ = LoadLaunchAppsAsync(fresh);
    }

    private async Task LoadLaunchAppsAsync(bool fresh)
    {
        _loadingApps = true;
        try
        {
            ShowLaunchApps(await _actions.LaunchAppsAsync(fresh));
        }
        catch (BackendException)
        {
            // The backend logged it; the page keeps what it showed.
        }
        finally
        {
            _loadingApps = false;
        }
    }

    /// <summary>The card's own answer (or the page's) about the apps: the page and the blocking follow it.</summary>
    public void ShowLaunchApps(LaunchAppsSnapshot apps)
    {
        if (Equals(_launchApps, apps)) return;

        _launchApps = apps;
        ShowSettings();
        LaunchAppsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ChangeMethods(LaunchMethods methods)
    {
        Change(draft => draft with { Methods = methods });
    }

    private async Task InstallHelperAsync(string id)
    {
        if (_installing.Contains(id)) return;

        _installing = new HashSet<string>(_installing) { id };
        ShowMethods();
        HelperInstallOutcome outcome;
        try
        {
            outcome = await _actions.InstallHelperAsync(id);
        }
        catch (BackendException error)
        {
            outcome = new HelperInstallOutcome(LaunchHelperState.Missing, false, error.Message);
        }

        _installing = _installing.Where(item => item != id).ToHashSet();
        var name = _launchApps is { } apps ? T.AppName(apps, id) : id;
        var note = outcome.Error is { } failure ? Texts.Fill(T.PluginInstallFailed, failure)
            : outcome.RestartNeeded ? Texts.Fill(T.PluginRestartNote, name) : "";
        _installNotes = new Dictionary<string, string>(_installNotes) { [id] = note };
        ShowMethods();
        await LoadLaunchAppsAsync(true);
    }

    /// <summary>The page's rows and the blocking from the apps, the saved methods and the draft.</summary>
    private void ShowMethods()
    {
        if (_launchApps is { } apps)
        {
            MethodRows = MethodsPage.Rows(apps, ShownMethods, T, _installing, _installNotes, ChooseDefaultMethodCommand,
                InstallHelperCommand);
            SubscriptionMethodRows = MethodsPage.SubscriptionRows(_tiles, apps, ShownMethods, T,
                ChooseSubscriptionMethodCommand);
        }

        Raise(nameof(IsSearchingApps));
        Raise(nameof(HasSubscriptionMethodRows));
        Raise(nameof(MethodBlockedBy));
        Raise(nameof(IsMethodBlocked));
        Raise(nameof(MethodBlockedText));
    }

    /// <summary>The settings closed: install notes are forgotten (the apps stay known for the card).</summary>
    private void ForgetMethods()
    {
        _installNotes = new Dictionary<string, string>();
    }
}
