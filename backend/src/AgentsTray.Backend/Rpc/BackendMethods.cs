using System.Text.Json;
using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Folders;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Machines;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Json;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Rpc;

/// <summary>
///     The protocol's methods over the backend's API, one call each (<see cref="BackendProtocol" />). A call runs on the
///     connection's reading thread up to its first wait: a change of the settings or subscriptions is made, saved and
///     published there, in the order the requests came.
/// </summary>
public sealed class BackendMethods
{
    /// <summary>The methods served, for the protocol's tests.</summary>
    public IReadOnlyCollection<string> Names => _methods.Keys;

    /// <summary>The parameter that names a call's machine.</summary>
    private const string MachineIdParameter = "machineId";

    private readonly LocalBackend _backend;
    private readonly Dictionary<string, Func<RpcParams, CancellationToken, Task<JsonElement?>>> _methods =
        new(StringComparer.Ordinal);

    public BackendMethods(LocalBackend backend)
    {
        _backend = backend;
        AddMachines();
        AddSessions();
        AddSubscriptions();
        AddSettings();
        AddInstallations();
        AddLaunch();
        AddFolders();
        AddAskpass();
    }

    public Task<JsonElement?> HandleAsync(string method, RpcParams parameters, CancellationToken cancel)
    {
        return _methods.TryGetValue(method, out var call)
            ? call(parameters, cancel)
            : throw RpcException.UnknownMethod(method);
    }

    private void AddMachines()
    {
        var machines = _backend.Machines;
        Add(BackendProtocol.MachinesList, (_, c) => machines.ListAsync(c));
        Add(BackendProtocol.MachinesHostKey,
            (p, c) => machines.HostKeyAsync(p.Get<string>("address"), p.Get<int>("port"), c));
        Add(BackendProtocol.MachinesTrustHostKey, (p, c) =>
            machines.TrustHostKeyAsync(p.Get<string>("address"), p.Get<int>("port"), p.Get<string>("fingerprint"), c));
        Add(BackendProtocol.MachinesPublicKeys, (_, c) => machines.PublicKeysAsync(c));
        Add(BackendProtocol.MachinesCreateKey, (_, c) => machines.CreateKeyAsync(c));
        Add(BackendProtocol.MachinesProbe, (p, c) => machines.ProbeAsync(p.Get<SetupLogin>("login"), c));
        Add(BackendProtocol.MachinesSetUp, (p, c) =>
            machines.SetUpAsync(p.Get<string>("run"), p.Get<string>("session"), p.Get<SetupRequest>("request"), c));
        Add(BackendProtocol.MachinesUpdate,
            (p, c) => machines.UpdateAsync(p.Get<string>("run"), p.Get<string>("machineId"), c));
        Add(BackendProtocol.MachinesClean, (p, c) => machines.CleanAsync(p.Get<string>("run"),
            p.Optional<string>("machineId"), p.Optional<string>("session"), p.Get<CleanData>("data"), c));
        AddVoid(BackendProtocol.MachinesRemove, (p, c) => machines.RemoveAsync(p.Get<string>("machineId"), c));
        Add(BackendProtocol.MachinesRename,
            (p, c) => machines.RenameAsync(p.Get<string>("machineId"), p.Get<string>("name"), c));
        Add(BackendProtocol.MachinesCancel, (p, c) => machines.CancelAsync(p.Get<string>("run"), c));
        AddVoid(BackendProtocol.MachinesEndSession, (p, c) => machines.EndSessionAsync(p.Get<string>("session"), c));
    }

    private void AddSessions()
    {
        var sessions = _backend.Sessions;
        Add(BackendProtocol.SessionsScan, (p, c) => sessions.ScanAsync(p.Get<SessionsQuery>("query"), c));
        Add(BackendProtocol.SessionsHistory,
            (p, c) => sessions.HistoryAsync(p.Optional<List<string>>("excludeIds") ?? [], p.Get<int>("max"), c));
        Add(BackendProtocol.SessionsRecentFolders, (p, c) => sessions.RecentFoldersAsync(p.Get<int>("max"), c));
        Add(BackendProtocol.SessionsFocus, (p, c) => sessions.FocusAsync(MachineOf(p), p.Get<int>("pid"), c));
        Add(BackendProtocol.SessionsStop, (p, _) => sessions.StopAsync(p.Get<SessionStop>("stop")));
        Add(BackendProtocol.SessionsAttach, (p, _) => sessions.AttachAsync(MachineOf(p), p.Get<int>("pid")));
    }

    private void AddSubscriptions()
    {
        var subscriptions = _backend.Subscriptions;
        Add(BackendProtocol.SubscriptionsRename,
            (p, _) => subscriptions.RenameAsync(MachineOf(p), p.Get<string>("id"), p.Get<string>("name")));
        Add(BackendProtocol.SubscriptionsSetDefault,
            (p, _) => subscriptions.SetDefaultAsync(MachineOf(p), p.Get<string>("id")));
        Add(BackendProtocol.SubscriptionsRemove, (p, _) => subscriptions.RemoveAsync(MachineOf(p), p.Get<string>("id")));
        AddVoid(BackendProtocol.SubscriptionsDeleteFolder, (p, _) =>
            subscriptions.DeleteFolderAsync(MachineOf(p), p.Get<AgentKind>("agent"), p.Get<string>("id")));
        Add(BackendProtocol.SubscriptionsSeedChoices,
            (p, _) => subscriptions.SeedChoicesAsync(MachineOf(p), p.Get<AgentKind>("agent")));
        Add(BackendProtocol.SubscriptionsAddWithFolder, (p, _) => subscriptions.AddWithFolderAsync(MachineOf(p),
            p.Get<AgentKind>("agent"), p.Get<string>("name"), p.Get<List<SeedItem>>("items")));
        Add(BackendProtocol.SubscriptionsAddWithToken, (p, _) =>
            subscriptions.AddWithTokenAsync(MachineOf(p), p.Get<string>("name"), p.Get<string>("token")));
    }

    private void AddSettings()
    {
        var settings = _backend.Settings;
        AddVoid(BackendProtocol.SettingsApply, (p, _) => settings.ApplyAsync(p.Get<SettingsDraft>("draft")));
        AddVoid(BackendProtocol.SettingsSetLanguage, (p, _) => settings.SetLanguageAsync(p.Get<Language>("language")));
        AddVoid(BackendProtocol.SettingsSetTerminal,
            (p, _) => settings.SetTerminalAsync(p.Get<TerminalTarget>("terminal")));
        AddVoid(BackendProtocol.SettingsSetHotkey,
            (p, _) => settings.SetHotkeyAsync(p.Get<HotkeyAction>("action"), p.Optional<Hotkey>("hotkey")));
        AddVoid(BackendProtocol.SettingsSetTileLook,
            (p, _) => settings.SetTileLookAsync(MachineOf(p), p.Get<string>("id"), p.Get<TileLook>("look")));
        AddVoid(BackendProtocol.SettingsShowAllTiles, (_, _) => settings.ShowAllTilesAsync());
        AddVoid(BackendProtocol.SettingsSetSubscriptionView,
            (p, _) => settings.SetSubscriptionViewAsync(p.Get<TileMode>("view")));
        AddVoid(BackendProtocol.SettingsPinFolder, (p, _) => settings.PinFolderAsync(p.Optional<string>("folder")));
        AddVoid(BackendProtocol.SettingsSetDefaultAgent,
            (p, _) => settings.SetDefaultAgentAsync(p.Get<AgentKind>("agent")));
        AddVoid(BackendProtocol.SettingsSetHistoryFolders,
            (p, _) => settings.SetHistoryFoldersAsync(p.Get<HistoryFolders>("folders")));
        AddVoid(BackendProtocol.SettingsSetHiddenFolders,
            (p, _) => settings.SetHiddenFoldersAsync(p.Get<HiddenFolders>("folders")));
        AddVoid(BackendProtocol.SettingsTogglePinnedSession,
            (p, _) => settings.TogglePinnedSessionAsync(p.Get<RecentSession>("session")));
        AddVoid(BackendProtocol.SettingsSetSubscriptionConfig, (p, _) => settings.SetSubscriptionConfigAsync(
            MachineOf(p), p.Get<AgentKind>("agent"), p.Get<string>("accountId"), p.Optional<string>("choice")));
        AddVoid(BackendProtocol.SettingsSetVersionPref, (p, _) =>
            settings.SetVersionPrefAsync(MachineOf(p), p.Get<AgentKind>("agent"), p.Get<AgentVersionPref>("pref")));
        AddVoid(BackendProtocol.SettingsSetSubscriptionLaunch, (p, _) => settings.SetSubscriptionLaunchAsync(
            MachineOf(p), p.Get<AgentKind>("agent"), p.Get<string>("accountId"), p.Optional<string>("appId")));
    }

    private void AddInstallations()
    {
        var installations = _backend.Installations;
        Add(BackendProtocol.InstallationsSnapshot, (p, c) => installations.SnapshotAsync(MachineOf(p), c));
        Add(BackendProtocol.InstallationsScan,
            (p, c) => installations.ScanAsync(MachineOf(p), p.Get<AgentKind>("agent"), c));
        Add(BackendProtocol.InstallationsCachedFeed,
            (p, _) => installations.CachedFeedAsync(MachineOf(p), p.Get<AgentKind>("agent")));
        Add(BackendProtocol.InstallationsFeed,
            (p, c) => installations.FeedAsync(MachineOf(p), p.Get<AgentKind>("agent"), p.Get<bool>("refresh"), c));
        Add(BackendProtocol.InstallationsInstallMethods,
            (p, _) => installations.InstallMethodsAsync(MachineOf(p), p.Get<AgentKind>("agent")));
        Add(BackendProtocol.InstallationsPlanInstall, (p, _) =>
            installations.PlanInstallAsync(MachineOf(p), p.Get<AgentKind>("agent"), p.Get<InstallMethod>("method")));
        Add(BackendProtocol.InstallationsPlanSwitch, (p, _) =>
            installations.PlanSwitchAsync(p.Get<AgentInstall>("install"), p.Get<string>("version")));
        Add(BackendProtocol.InstallationsPlanUninstall,
            (p, _) => installations.PlanUninstallAsync(p.Get<AgentInstall>("install")));
        Add(BackendProtocol.InstallationsSetFreeze,
            (p, _) => installations.SetFreezeAsync(MachineOf(p), p.Get<AgentKind>("agent"), p.Get<bool>("frozen")));
    }

    private void AddLaunch()
    {
        var launch = _backend.Launch;
        Add(BackendProtocol.LaunchLaunch, (p, _) => launch.LaunchAsync(p.Get<LaunchRequest>("request")));
        Add(BackendProtocol.LaunchCancel, (p, _) => launch.CancelAsync(p.Get<string>("id")));
        Add(BackendProtocol.LaunchSetupToken, (p, _) => launch.SetupTokenAsync(MachineOf(p)));
        Add(BackendProtocol.LaunchInstall,
            (p, _) => launch.InstallAsync(MachineOf(p), p.Get<AgentKind>("agent"), p.Get<InstallMethod>("method")));
        Add(BackendProtocol.LaunchSwitch,
            (p, _) => launch.SwitchAsync(p.Get<AgentInstall>("install"), p.Get<string>("version")));
        Add(BackendProtocol.LaunchUninstall, (p, _) => launch.UninstallAsync(p.Get<AgentInstall>("install")));
        Add(BackendProtocol.LaunchOpenFolder, (p, _) => launch.OpenFolderAsync(p.Get<string>("folder")));
        Add(BackendProtocol.LaunchOpenDataFolder, (_, _) => launch.OpenDataFolderAsync());
        Add(BackendProtocol.LaunchAutomaticTerminal, (_, _) => launch.AutomaticTerminalAsync());
        Add(BackendProtocol.LaunchApps, (p, _) => launch.AppsAsync(p.Optional<bool>("fresh")));
        Add(BackendProtocol.LaunchInstallHelper, (p, _) => launch.InstallHelperAsync(p.Get<string>("appId")));
        Add(BackendProtocol.LaunchSetupTokenCommand, (_, _) => launch.SetupTokenCommandAsync());
        Add(BackendProtocol.LaunchSignInCommand,
            (p, _) => launch.SignInCommandAsync(p.Get<AgentKind>("agent"), p.Get<string>("accountId")));
        Add(BackendProtocol.LaunchInstallCommand,
            (p, _) => launch.InstallCommandAsync(p.Get<AgentKind>("agent"), p.Get<InstallMethod>("method")));
        Add(BackendProtocol.LaunchSwitchCommand,
            (p, _) => launch.SwitchCommandAsync(p.Get<AgentInstall>("install"), p.Get<string>("version")));
        Add(BackendProtocol.LaunchUninstallCommand,
            (p, _) => launch.UninstallCommandAsync(p.Get<AgentInstall>("install")));
        Add(BackendProtocol.LaunchPrepareFolder, (p, _) => launch.PrepareFolderAsync(p.Get<string>("name")));
        _methods[BackendProtocol.LaunchSettings] = (p, _) =>
        {
            var query = new LaunchQuery(p.Get<AgentKind>("agent"), p.Get<string>("account"), p.Optional<string>("config"));
            using var answer = JsonDocument.Parse(LaunchWire.Encode(_backend.AnswerLaunch(query)));
            return Task.FromResult<JsonElement?>(answer.RootElement.Clone());
        };
    }

    private void AddFolders()
    {
        var folders = _backend.Folders;
        Add(BackendProtocol.FoldersList, (_, c) => folders.ListAsync(c));
        Add(BackendProtocol.FoldersMap, (p, c) => folders.MapAsync(p.Get<string>("machineId"), p.Get<string>("folder"),
            p.Optional<FolderAnswers>("answers"), c));
        AddVoid(BackendProtocol.FoldersUnmap, (p, c) => folders.UnmapAsync(p.Get<string>("machineId"),
            p.Get<string>("folder"), p.Optional<bool>("deleteCopy"), c));
        Add(BackendProtocol.FoldersSetIgnores, (p, c) => folders.SetIgnoresAsync(p.Get<string>("machineId"),
            p.Get<string>("folder"), p.Optional<List<string>>("ignores") ?? [], c));
        Add(BackendProtocol.FoldersResolve, (p, c) => folders.ResolveAsync(p.Get<string>("machineId"),
            p.Get<string>("folder"), p.Get<FolderResolution>("resolution"), c));
        Add(BackendProtocol.FoldersExchange,
            (p, c) => folders.ExchangeAsync(p.Get<string>("machineId"), p.Get<string>("folder"), c));
        Add(BackendProtocol.FoldersPrepareCopy,
            (p, c) => folders.PrepareCopyAsync(p.Get<string>("name"), p.Get<CopySetup>("setup"), c));
        Add(BackendProtocol.FoldersCopyRefs, (p, c) => folders.CopyRefsAsync(p.Get<string>("name"), c));
        Add(BackendProtocol.FoldersMoveCopyRefs, (p, c) =>
            folders.MoveCopyRefsAsync(p.Get<string>("name"), p.Optional<List<RefMove>>("moves") ?? [], c));
        Add(BackendProtocol.FoldersSetAsideInCopy,
            (p, c) => folders.SetAsideInCopyAsync(p.Get<string>("name"), p.Get<string>("path"), c));
        AddVoid(BackendProtocol.FoldersRemoveCopy, (p, c) => folders.RemoveCopyAsync(p.Get<string>("name"), c));
    }

    /// <summary>ssh's askpass helper (the CLI) asks for a setup run's password; neither it nor the reference is logged.</summary>
    private void AddAskpass()
    {
        Add(BackendProtocol.AskpassPassword, (p, _) => Task.FromResult(
            _backend.Remote.Askpass.Answer(p.Get<string>("reference")) ??
            throw new BackendException(BackendErrorCode.InvalidArgument, "No password is held for this reference.")));
    }

    /// <summary>The machine a call names: its optional <c>machineId</c>; absent or null = this computer.</summary>
    private static string? MachineOf(RpcParams parameters)
    {
        return parameters.Optional<string>(MachineIdParameter);
    }

    /// <summary>A method with a result, written as its declared type (a hierarchy with its kind).</summary>
    private void Add<T>(string name, Func<RpcParams, CancellationToken, Task<T>> call)
    {
        _methods[name] = async (parameters, cancel) =>
            JsonSerializer.SerializeToElement(await call(parameters, cancel).ConfigureAwait(false), ProtocolJson.Info<T>());
    }

    /// <summary>A method without a result: null once it is done.</summary>
    private void AddVoid(string name, Func<RpcParams, CancellationToken, Task> call)
    {
        _methods[name] = async (parameters, cancel) =>
        {
            await call(parameters, cancel).ConfigureAwait(false);
            return null;
        };
    }
}
