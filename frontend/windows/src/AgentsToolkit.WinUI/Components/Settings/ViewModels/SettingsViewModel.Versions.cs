using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agent versions page (Installations): a select picks the machine once a server is stored (this computer, or a
///     server: its installs, version lists and plans are that server's, and its choices are written there), a select picks
///     the agent, the table lists its installs found by the scan (the radio drafts
///     the one the tray runs), the select under it picks a version for the selected install and "Switch…" opens a terminal
///     doing it; "Freeze updates" is drafted like every choice and written by OK / Apply. The scan runs when the page
///     shows
///     and again while it stays open (a switch in a terminal shows up by itself); the version list comes from the feeds,
///     an hour old at most.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static readonly TimeSpan RescanEvery = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryFeedAfter = TimeSpan.FromMinutes(1);
    private ICommand? _chooseInstall;
    private ICommand? _chooseInstallMethod;
    private ICommand? _chooseTarget;
    private ICommand? _chooseVersionAgent;

    private IReadOnlyDictionary<AgentKind, (FeedView View, DateTime AtUtc)> _feeds =
        new Dictionary<AgentKind, (FeedView, DateTime)>();

    private IReadOnlyDictionary<AgentKind, bool>? _freezesInFlight;
    private readonly HashSet<string> _planning = [];
    private IReadOnlyDictionary<string, SwitchPlan> _plans = new Dictionary<string, SwitchPlan>();
    private IReadOnlyDictionary<AgentKind, IReadOnlyList<InstallMethod>> _installMethods =
        new Dictionary<AgentKind, IReadOnlyList<InstallMethod>>();
    private ICommand? _openInstall;
    private InstallMethod? _installMethod;
    private IReadOnlyList<SelectOption> _installMethodOptions = [];
    private IReadOnlyList<InstallRow> _installRows = [];
    private ICommand? _keepVersion;
    private ICommand? _rescan;
    private bool _rescanPending;
    private DateTime _scannedAtUtc = DateTime.MinValue;
    private bool _scanning;
    private ICommand? _selectInstall;
    private object? _selectedInstallMethod;
    private object? _selectedTarget;

    private VersionsSnapshot _snapshot = VersionsSnapshot.Empty;
    private ICommand? _switchBack;
    private string? _switchInstall;
    private ICommand? _openSwitch;
    private IReadOnlyList<SelectOption> _targetOptions = [];
    private string? _targetVersion;
    private ICommand? _toggleFreeze;
    private ICommand? _openUninstall;
    private AgentKind? _versionAgent;
    private IReadOnlyList<SelectOption> _versionAgents = [];
    private VersionsPageModel? _versionsModel;
    private VersionsPageView _versionsView = VersionsPageView.Empty;
    private string? _versionMachine;

    /// <summary>A server's drafted version choices (this computer's are in the draft), saved there by OK / Apply.</summary>
    private IReadOnlyDictionary<string, VersionChoices> _serverVersions = new Dictionary<string, VersionChoices>();

    /// <summary>The machine the Installations page shows: <see cref="MachineIds.Local" />, or a server's id.</summary>
    public object SelectedVersionMachine => ShownVersionMachine ?? MachineIds.Local;

    /// <summary>The machine shown is a server that is not connected: why, and that its installs wait for it.</summary>
    public string VersionsMachineNote => MachineNote(ShownVersionMachine);

    public bool HasVersionsMachineNote => VersionsMachineNote.Length > 0;

    /// <summary>The installs table's label: this computer's, or the server's by its name.</summary>
    public string InstallsFieldText =>
        _servers.FirstOrDefault(server => server.Id == ShownVersionMachine) is { } server
            ? Texts.Fill(T.InstallsFieldOn, server.Name)
            : T.InstallsField;

    public ICommand ChooseVersionMachineCommand => _chooseVersionMachine ??= new RelayCommand<string>(ChooseVersionMachine);

    private ICommand? _chooseVersionMachine;

    /// <summary>The server the page shows while it is stored; null for this computer.</summary>
    private string? ShownVersionMachine =>
        _versionMachine is { } id && _servers.Any(server => server.Id == id) ? id : null;

    /// <summary>The version choices of the machine shown as saved: this computer's settings, else the server's.</summary>
    private AgentVersionPrefs ShownVersionPrefs => ShownVersionMachine is { } machine
        ? _state?.VersionsOf(machine) ?? AgentVersionPrefs.None
        : _config?.Versions ?? AgentVersionPrefs.None;

    /// <summary>The drafted choices of the machine shown.</summary>
    private VersionChoices? ShownVersionChoices => ShownVersionMachine is { } machine
        ? _serverVersions.GetValueOrDefault(machine)
        : _draft.Versions;

    public IReadOnlyList<SelectOption> VersionAgentOptions
    {
        get => _versionAgents;
        private set => SetList(ref _versionAgents, value);
    }

    public object SelectedVersionAgent => ShownVersionAgent;

    public IReadOnlyList<InstallRow> InstallRows
    {
        get => _installRows;
        private set => SetList(ref _installRows, value);
    }

    public IReadOnlyList<SelectOption> TargetVersionOptions
    {
        get => _targetOptions;
        private set => SetList(ref _targetOptions, value);
    }

    public object? SelectedTargetVersion
    {
        get => _selectedTarget;
        private set => Set(ref _selectedTarget, value);
    }

    public VersionsPageView VersionsView
    {
        get => _versionsView;
        private set => Set(ref _versionsView, value);
    }

    public bool HasNoInstallRows => InstallRows.Count == 0;

    /// <summary>The methods an agent without installs can be installed with (empty while it has one).</summary>
    public IReadOnlyList<SelectOption> InstallMethodOptions
    {
        get => _installMethodOptions;
        private set => SetList(ref _installMethodOptions, value);
    }

    public object? SelectedInstallMethod
    {
        get => _selectedInstallMethod;
        private set => Set(ref _selectedInstallMethod, value);
    }

    public ICommand ChooseVersionAgentCommand => _chooseVersionAgent ??= new RelayCommand<AgentKind>(agent =>
    {
        _versionAgent = agent;
        _switchInstall = null;
        _targetVersion = null;
        _installMethod = null;
        UpdateVersions();
        EnsureFeed(agent, false);
    });

    public ICommand ChooseInstallMethodCommand => _chooseInstallMethod ??= new RelayCommand<InstallMethod>(method =>
    {
        _installMethod = method;
        UpdateVersions();
    });

    /// <summary>"Install…": the install's sheet (docs/settings-sheets/PLAN.md), while the agent has no install.</summary>
    public ICommand OpenInstallCommand => _openInstall ??= new RelayCommand(() => OpenVersionsSheet(VersionsSheetKind.Install));

    /// <summary>"Switch version…": the switch's sheet for the selected install.</summary>
    public ICommand OpenSwitchCommand => _openSwitch ??= new RelayCommand(() => OpenVersionsSheet(VersionsSheetKind.Switch));

    /// <summary>"Uninstall…": the removal's sheet for the selected install; the sheet is the question.</summary>
    public ICommand OpenUninstallCommand => _openUninstall ??=
        new RelayCommand(() => OpenVersionsSheet(VersionsSheetKind.Uninstall));

    public bool CanOpenInstall => HasNoInstallRows;

    /// <summary>An install is selected: it can be switched or removed (its sheet says when it cannot).</summary>
    public bool CanOpenInstallActions => _versionsModel?.Selected is not null;

    public ICommand RescanCommand => _rescan ??= new RelayCommand(() =>
    {
        _plans = new Dictionary<string, SwitchPlan>();
        RefreshVersions(true);
    });

    public ICommand ChooseTargetVersionCommand => _chooseTarget ??= new RelayCommand<string>(version =>
    {
        _targetVersion = version;
        UpdateVersions();
    });

    public ICommand ToggleFreezeCommand => _toggleFreeze ??= new RelayCommand(() =>
    {
        var agent = ShownVersionAgent;
        if (!VersionsView.CanFreeze) return;

        var next = !VersionsView.FreezeChecked;
        ChangeVersions(choices => next == _snapshot.FreezeOf(agent).IsFrozen
            ? choices.WithoutFreeze(agent)
            : choices.WithFreeze(agent, next));
    });

    public ICommand SwitchBackCommand => _switchBack ??= new RelayCommand(() =>
    {
        var agent = ShownVersionAgent;
        if (_versionsModel?.Tray is { } tray && ShownVersionPrefs.For(agent).Pinned is { } pinned &&
            VersionsView.CanSwitchBack) _actions.SwitchVersion(tray, pinned);
    });

    public ICommand KeepVersionCommand => _keepVersion ??= new RelayCommand(() =>
    {
        if (_versionsModel?.Tray?.Version is { } version)
            _actions.PinVersion(ShownVersionMachine, ShownVersionAgent, version);
    });

    private ICommand ChooseInstallCommand => _chooseInstall ??= new RelayCommand<string>(executable =>
    {
        var agent = ShownVersionAgent;
        var installs = _snapshot.For(agent);
        var saved = installs.Find(ShownVersionPrefs.For(agent).Install) ?? installs.Default;
        _switchInstall = executable;
        ChangeVersions(choices => saved is not null && AgentInstalls.SamePath(saved.Executable, executable)
            ? choices.WithoutInstall(agent)
            : choices.WithInstall(agent, executable));
    });

    private ICommand SelectInstallCommand => _selectInstall ??= new RelayCommand<string>(executable =>
    {
        _switchInstall = executable;
        _targetVersion = null;
        UpdateVersions();
    });

    /// <summary>
    ///     The agent the page shows: the chosen one, else the default agent while it is found, else the first one found,
    ///     else Claude.
    /// </summary>
    private AgentKind ShownVersionAgent
    {
        get
        {
            if (_versionAgent is { } chosen) return chosen;

            var found = FoundVersionAgents();
            return _config is { } config && ShownVersionMachine is null && found.Contains(config.DefaultAgent)
                ? config.DefaultAgent
                : found.FirstOrDefault(AgentKind.Claude);
        }
    }

    /// <summary>The page shows or stays open: scan again (at most every few seconds unless forced) and load the version list.</summary>
    private void RefreshVersions(bool force)
    {
        if (!_scanning && (force || DateTime.UtcNow - _scannedAtUtc > RescanEvery)) _ = ScanVersionsAsync(force);

        // Asked for every agent at once: an agent picked later shows its methods without waiting for the backend.
        foreach (var agent in AgentOrder) InstallMethodsOf(agent);
        EnsureFeed(ShownVersionAgent, force);
    }

    private async Task ScanVersionsAsync(bool force)
    {
        _scanning = true;
        var machine = ShownVersionMachine;
        try
        {
            var scanned = await _actions.ScanVersionsAsync(machine);
            if (machine != ShownVersionMachine) return;

            // A scan that started before a freeze was written must not show the old state.
            _snapshot = _freezesInFlight is { } writing ? scanned.WithFreezes(writing) : scanned;
            _scannedAtUtc = DateTime.UtcNow;
            UpdateVersions();
            if (force) Raise(nameof(SelectedVersionAgent));
        }
        finally
        {
            _scanning = false;
            if (_rescanPending)
            {
                _rescanPending = false;
                _ = ScanVersionsAsync(false);
            }
        }
    }

    /// <summary>The freezes as applied until the write ends, then a scan reads them back (a failed write shows as it is).</summary>
    private async Task ApplyFreezesAsync(VersionChoices choices)
    {
        _freezesInFlight = choices.Freezes;
        _snapshot = _snapshot.WithFreezes(choices.Freezes);
        UpdateVersions();
        try
        {
            await _actions.ApplyFreezesAsync(choices);
        }
        finally
        {
            _freezesInFlight = null;
            RescanVersionsNow();
        }
    }

    /// <summary>A scan right away (after a scan in progress, which may predate the change).</summary>
    private void RescanVersionsNow()
    {
        if (_scanning)
        {
            _rescanPending = true;
            return;
        }

        _ = ScanVersionsAsync(false);
    }

    /// <summary>The cached list at once, then a fetch when it is missing or old (a failure is tried again after a minute).</summary>
    private void EnsureFeed(AgentKind agent, bool refresh)
    {
        _ = EnsureFeedAsync(agent, refresh);
    }

    private async Task EnsureFeedAsync(AgentKind agent, bool refresh)
    {
        var known = _feeds.GetValueOrDefault(agent);
        if (known.View is { Loading: true }) return;

        if (known.View is null)
        {
            var cached = await CachedFeedAsync(agent);
            // Another call may have started a fetch meanwhile.
            known = _feeds.GetValueOrDefault(agent);
            if (known.View is { Loading: true }) return;

            if (known.View is null && cached is not null)
            {
                known = (new FeedView(cached, false, null), DateTime.MinValue);
                SetFeed(agent, known.View, known.AtUtc);
            }
        }

        var fresh = known.View?.Feed is { } feed && feed.IsFresh(DateTimeOffset.UtcNow);
        var failedLately = known.View?.Error is not null && DateTime.UtcNow - known.AtUtc < RetryFeedAfter;
        if (refresh || (!fresh && !failedLately)) _ = LoadFeedAsync(agent, refresh, known.View?.Feed);
    }

    private async Task LoadFeedAsync(AgentKind agent, bool refresh, AgentFeed? previous)
    {
        SetFeed(agent, new FeedView(previous, true, null), DateTime.UtcNow);
        var machine = ShownVersionMachine;
        try
        {
            var feed = await _actions.VersionFeedAsync(machine, agent, refresh);
            if (machine == ShownVersionMachine) SetFeed(agent, new FeedView(feed, false, null), DateTime.UtcNow);
        }
        catch (BackendException error)
        {
            if (machine == ShownVersionMachine)
                SetFeed(agent, new FeedView(previous, false, error.Message), DateTime.UtcNow);
        }
    }

    private async Task<AgentFeed?> CachedFeedAsync(AgentKind agent)
    {
        try
        {
            return await _actions.CachedVersionFeedAsync(ShownVersionMachine, agent);
        }
        catch (BackendException)
        {
            return null;
        }
    }

    private void SetFeed(AgentKind agent, FeedView view, DateTime atUtc)
    {
        _feeds = new Dictionary<AgentKind, (FeedView, DateTime)>(_feeds) { [agent] = (view, atUtc) };
        UpdateVersions();
    }

    /// <summary>The agents with an install the scan found, or counted as installed by the card.</summary>
    private List<AgentKind> FoundVersionAgents()
    {
        var installed = ShownVersionMachine is { } machine ? _scan?.InstalledOn(machine) ?? [] : _installed;
        return AgentOrder.Where(agent => !_snapshot.For(agent).IsEmpty || installed.Contains(agent)).ToList();
    }

    /// <summary>The agents found, else every agent (the configurations page offers these).</summary>
    private IReadOnlyList<AgentKind> FoundOrAllAgents()
    {
        var found = FoundVersionAgents();
        return found.Count > 0 ? found : AgentOrder;
    }

    /// <summary>Every agent: one without installs is offered too, to be installed from here; its name says so.</summary>
    private IReadOnlyList<SelectOption> VersionAgentChoices()
    {
        return AgentOrder
            .Select(kind => new SelectOption(kind, _snapshot.For(kind).IsEmpty
                ? $"{AgentKinds.DisplayName(kind)} ({T.NotInstalledMark})"
                : AgentKinds.DisplayName(kind)))
            .ToList();
    }

    /// <summary>Rebuilds the page from the scan, the feeds, the draft and the picks.</summary>
    private void UpdateVersions()
    {
        var agent = ShownVersionAgent;
        VersionAgentOptions = VersionAgentChoices();
        MachineOptions = MachineChoices();
        var model = VersionsPage.Build(new VersionsPageInput(
            agent, _snapshot.For(agent), _snapshot.FreezeOf(agent),
            ShownVersionPrefs.For(agent),
            ShownVersionChoices?.InstallOf(agent), ShownVersionChoices?.FreezeOf(agent), _switchInstall, _targetVersion,
            _feeds.GetValueOrDefault(agent).View ?? FeedView.None, PlanSafely, T,
            InstallMethodsOf(agent), _installMethod, method => PlanInstallSafely(agent, method),
            PlanUninstallSafely));
        _versionsModel = model;
        InstallMethodOptions =
            model.InstallOptions.Select(option => new SelectOption(option.Method, option.Text)).ToList();
        SelectedInstallMethod = model.InstallMethod;
        InstallRows = model.Lines
            .Select(line => new InstallRow(line.Executable, line.Method, line.Version, line.IsTray, line.IsOnPath,
                line.IsSelected, T.OnPathMark,
                ChooseInstallCommand, SelectInstallCommand))
            .ToList();
        TargetVersionOptions = model.Choices.Select(choice => new SelectOption(choice.Version, choice.Text)).ToList();
        SelectedTargetVersion = model.Target;
        VersionsView = model.View;
        Raise(nameof(HasNoInstallRows));
        Raise(nameof(SelectedVersionAgent));
        Raise(nameof(SelectedVersionMachine));
        Raise(nameof(VersionsMachineNote));
        Raise(nameof(HasVersionsMachineNote));
        Raise(nameof(InstallsFieldText));
        Raise(nameof(CanOpenInstall));
        Raise(nameof(CanOpenInstallActions));
        (Sheet as VersionsSheetViewModel)?.Refresh();
    }

    private SwitchPlan? PlanSafely(AgentInstall install, string version)
    {
        return PlanOf($"switch|{install.Executable}|{install.Version}|{version}",
            () => _actions.PlanSwitchAsync(install, version));
    }

    private SwitchPlan? PlanUninstallSafely(AgentInstall install)
    {
        return PlanOf($"uninstall|{install.Executable}|{install.Version}", () => _actions.PlanUninstallAsync(install));
    }

    private SwitchPlan? PlanInstallSafely(AgentKind agent, InstallMethod method)
    {
        var machine = ShownVersionMachine;
        return PlanOf($"install|{machine}|{agent}|{method}", () => _actions.PlanInstallAsync(machine, agent, method));
    }

    /// <summary>
    ///     A plan the backend made already, else null: it is asked for, and the page is built again when it arrives. A plan
    ///     it cannot make (an install it no longer finds) shows as one that cannot run.
    /// </summary>
    private SwitchPlan? PlanOf(string key, Func<Task<SwitchPlan>> plan)
    {
        if (_plans.TryGetValue(key, out var known)) return known;

        if (_planning.Add(key)) _ = LoadPlanAsync(key, plan);
        return null;
    }

    private async Task LoadPlanAsync(string key, Func<Task<SwitchPlan>> plan)
    {
        SwitchPlan result;
        try
        {
            result = await plan();
        }
        catch (BackendException)
        {
            result = new SwitchPlan.Unsupported(SwitchBlock.UnknownInstall);
        }
        finally
        {
            _planning.Remove(key);
        }

        _plans = new Dictionary<string, SwitchPlan>(_plans) { [key] = result };
        UpdateVersions();
    }

    /// <summary>The methods the agent can be installed with, once the backend said; null until then.</summary>
    private IReadOnlyList<InstallMethod>? InstallMethodsOf(AgentKind agent)
    {
        if (_installMethods.TryGetValue(agent, out var methods)) return methods;

        if (_planning.Add($"methods|{ShownVersionMachine}|{agent}")) _ = LoadInstallMethodsAsync(agent);
        return null;
    }

    private async Task LoadInstallMethodsAsync(AgentKind agent)
    {
        IReadOnlyList<InstallMethod> methods;
        var machine = ShownVersionMachine;
        try
        {
            methods = await _actions.InstallMethodsAsync(machine, agent);
        }
        catch (BackendException)
        {
            // A machine that cannot answer offers no method; the page says why it cannot install.
            methods = [];
        }
        finally
        {
            _planning.Remove($"methods|{machine}|{agent}");
        }

        if (machine != ShownVersionMachine) return;

        _installMethods = new Dictionary<AgentKind, IReadOnlyList<InstallMethod>>(_installMethods) { [agent] = methods };
        UpdateVersions();
    }

    /// <summary>The machine select: another machine's installs, lists and plans, read afresh.</summary>
    private void ChooseVersionMachine(string machineId)
    {
        var machine = MachineIds.IsLocal(machineId) ? null : machineId;
        if (machine == _versionMachine) return;

        _versionMachine = machine;
        _versionAgent = null;
        _snapshot = VersionsSnapshot.Empty;
        _scannedAtUtc = DateTime.MinValue;
        _feeds = new Dictionary<AgentKind, (FeedView, DateTime)>();
        _installMethods = new Dictionary<AgentKind, IReadOnlyList<InstallMethod>>();
        ForgetVersionPicks();
        UpdateVersions();
        RefreshVersions(true);
    }

    /// <summary>A change of the machine shown's drafted choices: this computer's draft, or the server's own.</summary>
    private void ChangeVersions(Func<VersionChoices, VersionChoices> change)
    {
        if (ShownVersionMachine is not { } machine)
        {
            Change(draft =>
            {
                var choices = change(draft.Versions ?? VersionChoices.None);
                return draft with { Versions = choices.IsEmpty ? null : choices };
            });
            return;
        }

        var changed = change(_serverVersions.GetValueOrDefault(machine) ?? VersionChoices.None)
            .Against(ShownVersionPrefs) ?? VersionChoices.None;
        _serverVersions = changed.IsEmpty
            ? _serverVersions.Where(entry => entry.Key != machine).ToDictionary(entry => entry.Key, entry => entry.Value)
            : new Dictionary<string, VersionChoices>(_serverVersions) { [machine] = changed };
        ShowSettings();
    }

    /// <summary>The settings closed: the picks go, the scan and the lists stay for the next opening.</summary>
    private void ForgetVersionPicks()
    {
        _plans = new Dictionary<string, SwitchPlan>();
        _switchInstall = null;
        _targetVersion = null;
        _installMethod = null;
    }
}