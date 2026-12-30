using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     Settings › Launch › Method, laid out like Configurations: a select of the subscriptions ("All subscriptions" first),
///     then the table of the apps agents can start in (asked of the backend when the page shows) with the picked one's
///     method checked: the default for all of them, or a subscription's own ("Default (…)" follows the default). Drafted
///     like the other choices. An IDE needs the tray's plugin: "Install Plugin" installs it, and OK / Apply wait while a
///     chosen IDE lacks it.
/// </summary>
public sealed partial class SettingsViewModel
{
    public IReadOnlyList<SelectOption> MethodScopeOptions
    {
        get => _methodScopeOptions;
        private set => SetList(ref _methodScopeOptions, value);
    }

    /// <summary>The select's value: "All subscriptions" or a subscription's key (one that is gone falls back to all).</summary>
    public object SelectedMethodScope => ShownMethodScope;

    public IReadOnlyList<LaunchMethodRow> MethodRows
    {
        get => _methodRows;
        private set => SetList(ref _methodRows, value);
    }

    /// <summary>The radio column's header: the default for all subscriptions, a subscription's own choice otherwise.</summary>
    public string MethodChoiceColumn => IsAllMethodScope ? T.ColumnDefault : T.MethodColumnChosen;

    /// <summary>What the table sets, under it.</summary>
    public string MethodTableHelp => IsAllMethodScope ? T.MethodHelp : T.MethodSubscriptionsHelp;

    /// <summary>What the last installs said ("restart Rider…"), one line each, under the table.</summary>
    public string MethodNotes => string.Join(Environment.NewLine,
        MethodRows.Where(row => row.HasNote).Select(row => row.Note));

    public bool HasMethodNotes => MethodNotes.Length > 0;

    /// <summary>The apps are not known yet: the page says it is looking.</summary>
    public bool IsSearchingApps => _launchApps is null;

    /// <summary>The chosen IDE that lacks the plugin, when one blocks saving (only a drafted change of the methods does).</summary>
    public LaunchApp? MethodBlockedBy => _draft.Methods is null ? null : MethodsPage.BlockedBy(_launchApps, ShownMethods);

    public bool IsMethodBlocked => MethodBlockedBy is not null;

    public string MethodBlockedText =>
        MethodBlockedBy is { } app ? Texts.Fill(T.MethodSaveBlocked, T.AppName(app)) : "";

    /// <summary>The apps the card and its menus know (the settings' last answer, or the card's own).</summary>
    public LaunchAppsSnapshot? LaunchApps => _launchApps;

    /// <summary>Stop closes the agent's tab (the default).</summary>
    public bool StopClosesTab => ShownStopAction == StopAction.CloseTab;

    /// <summary>Stop closes the whole window that holds the agent (an IDE's, Windows Terminal's).</summary>
    public bool StopClosesWindow => ShownStopAction == StopAction.CloseWindow;

    public ICommand StopCloseTabCommand => _stopCloseTab ??=
        new RelayCommand(() => Change(draft => draft with { Stop = StopAction.CloseTab }));

    public ICommand StopCloseWindowCommand => _stopCloseWindow ??=
        new RelayCommand(() => Change(draft => draft with { Stop = StopAction.CloseWindow }));

    /// <summary>Agents may open sessions of other agents (docs/open-session/PLAN.md); off until ticked.</summary>
    public bool AgentsOpenSessions => ShownAgentSessions.Open;

    /// <summary>Agents may run other agents without a terminal; off until ticked.</summary>
    public bool AgentsRunHeadless => ShownAgentSessions.Headless;

    public ICommand ToggleAgentsOpenSessionsCommand => _toggleOpenSessions ??= new RelayCommand(() =>
    {
        var shown = ShownAgentSessions;
        Change(draft => draft with { AgentSessions = shown with { Open = !shown.Open } });
    });

    public ICommand ToggleAgentsRunHeadlessCommand => _toggleRunHeadless ??= new RelayCommand(() =>
    {
        var shown = ShownAgentSessions;
        Change(draft => draft with { AgentSessions = shown with { Headless = !shown.Headless } });
    });

    public ICommand ChooseMethodScopeCommand => _chooseMethodScope ??= new RelayCommand<string>(scope =>
    {
        _methodScope = scope ?? MethodsPage.AllScope;
        ShowMethods();
    });

    /// <summary>A row's radio: the default for all subscriptions, else the picked subscription's own (or none).</summary>
    private ICommand ChooseMethodCommand => _chooseMethod ??= new RelayCommand<string>(id =>
    {
        if (MethodsPage.ParseKey(ShownMethodScope) is var (agent, accountId))
            ChangeMethods(ShownMethods.WithSubscription(agent, accountId, id == MethodsPage.InheritRowId ? null : id));
        else
            ChangeMethods(ShownMethods.WithDefault(_launchApps is { } apps && id == apps.SystemId ? null : id));
    });

    private ICommand InstallHelperCommand => _installHelper ??= new RelayCommand<string>(id => _ = InstallHelperAsync(id));

    /// <summary>The methods the page shows: the drafted ones, else the saved ones.</summary>
    private LaunchMethods ShownMethods => _draft.Methods ?? _config?.LaunchMethods ?? LaunchMethods.None;

    /// <summary>The picked subscription while it is still listed, else all of them.</summary>
    private string ShownMethodScope =>
        MethodScopeOptions.Any(option => Equals(option.Value, _methodScope)) ? _methodScope : MethodsPage.AllScope;

    private bool IsAllMethodScope => ShownMethodScope == MethodsPage.AllScope;

    /// <summary>The Stop setting the page shows: the drafted one, else the saved one.</summary>
    private StopAction ShownStopAction => _draft.Stop ?? _config?.StopAction ?? StopAction.CloseTab;

    /// <summary>What agents may do with others as the page shows it: drafted, else saved.</summary>
    private AgentSessions ShownAgentSessions => _draft.AgentSessions ?? _config?.AgentSessions ?? AgentSessions.None;

    private ICommand? _chooseMethodScope;
    private ICommand? _toggleOpenSessions;
    private ICommand? _toggleRunHeadless;
    private ICommand? _chooseMethod;
    private ICommand? _installHelper;
    private ICommand? _stopCloseTab;
    private ICommand? _stopCloseWindow;
    private LaunchAppsSnapshot? _launchApps;
    private bool _loadingApps;
    private string _methodScope = MethodsPage.AllScope;
    private IReadOnlyList<SelectOption> _methodScopeOptions = [];
    private IReadOnlySet<string> _installing = new HashSet<string>();
    private IReadOnlyDictionary<string, string> _installNotes = new Dictionary<string, string>();
    private IReadOnlyList<LaunchMethodRow> _methodRows = [];

    /// <summary>Raised when the apps change (the card's tiles show their icons).</summary>
    public event EventHandler? LaunchAppsChanged;

    /// <summary>The page on <paramref name="agent" />'s subscription <paramref name="accountId" /> (a tile's "Edit launch methods…").</summary>
    public void ShowMethodsOf(AgentKind agent, string accountId)
    {
        _methodScope = MethodsPage.KeyOf(agent, accountId);
        ShowMethods();
    }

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

    /// <summary>The select, the table and the blocking from the apps, the subscriptions, the saved methods and the draft.</summary>
    private void ShowMethods()
    {
        MethodScopeOptions = MethodsPage.ScopeOptions(_tiles, T);
        if (_launchApps is { } apps)
            MethodRows = MethodsPage.Rows(apps, ShownMethods, ShownMethodScope, T, _installing, _installNotes,
                ChooseMethodCommand, InstallHelperCommand);

        Raise(nameof(SelectedMethodScope));
        Raise(nameof(MethodChoiceColumn));
        Raise(nameof(MethodTableHelp));
        Raise(nameof(MethodNotes));
        Raise(nameof(HasMethodNotes));
        Raise(nameof(IsSearchingApps));
        Raise(nameof(MethodBlockedBy));
        Raise(nameof(IsMethodBlocked));
        Raise(nameof(MethodBlockedText));
        Raise(nameof(StopClosesTab));
        Raise(nameof(StopClosesWindow));
        Raise(nameof(AgentsOpenSessions));
        Raise(nameof(AgentsRunHeadless));
    }

    /// <summary>The settings closed: install notes are forgotten and the page opens on all subscriptions again.</summary>
    private void ForgetMethods()
    {
        _installNotes = new Dictionary<string, string>();
        _methodScope = MethodsPage.AllScope;
    }
}
