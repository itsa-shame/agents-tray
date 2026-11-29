using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;

namespace AgentsTray.UI.Shell;

/// <summary>
/// The versions page's actions: scans (one at a time, on a background thread), the version feeds, a switch in a
/// terminal (<c>agents-tray-cli switch</c>), and the freeze written on OK / Apply with the version it was frozen at.
/// </summary>
public sealed partial class AgentActions
{
    private readonly object _scanLock = new();
    private AgentVersions? _versions;
    private VersionsSnapshot? _demoVersions;
    private Func<AgentKind, AgentFeed>? _demoFeed;

    /// <summary>The newest scan, for the card's "installed" check; null before the first.</summary>
    public VersionsSnapshot? LastVersions { get; private set; }

    private AgentVersions Versions => _versions ??= new AgentVersions(state.Paths, () => state.Accounts.Accounts, new HttpText());

    /// <summary>Screenshots: the page shows made-up installs and lists; nothing is scanned, fetched or written.</summary>
    public void UseDemoVersions(VersionsSnapshot snapshot, Func<AgentKind, AgentFeed> feed)
    {
        _demoVersions = snapshot;
        _demoFeed = feed;
    }

    public Task<VersionsSnapshot> ScanVersionsAsync() => _demoVersions is { } demo ? Task.FromResult(demo) : Task.Run(ScanVersions);

    /// <summary>Every install and freeze state; the probe's cache is not thread-safe, so scans never overlap.</summary>
    public VersionsSnapshot ScanVersions()
    {
        if (_demoVersions is { } demo)
        {
            return demo;
        }

        lock (_scanLock)
        {
            var installs = Versions.Scanner.ScanAll();
            var freezes = AgentKinds.All.ToDictionary(agent => agent, agent => Versions.Freeze.State(agent));
            var snapshot = new VersionsSnapshot(installs, freezes);
            LastVersions = snapshot;
            return snapshot;
        }
    }

    /// <summary>Fetched off the UI thread: the Codex tag list is large enough to parse there.</summary>
    public Task<AgentFeed> VersionFeedAsync(AgentKind agent, bool refresh) => _demoFeed is { } demo
        ? Task.FromResult(demo(agent))
        : Task.Run(() => Versions.Feeds.GetAsync(agent, refresh, CancellationToken.None));

    public AgentFeed? CachedVersionFeed(AgentKind agent) => _demoFeed is { } demo ? demo(agent) : Versions.Feeds.Cached(agent);

    public SwitchPlan PlanSwitch(AgentInstall install, string version) =>
        SwitchPlans.For(install, version, shell.Os, tool => _demoVersions is not null ? tool : Versions.FindTool(tool, install.Executable));

    public IReadOnlyList<InstallMethod> InstallMethods(AgentKind agent) => InstallPlans.Methods(agent, shell.Os);

    public SwitchPlan PlanInstall(AgentKind agent, InstallMethod method) =>
        InstallPlans.For(agent, method, shell.Os, tool => _demoVersions is not null ? tool : Versions.FindTool(tool, null));

    public void InstallAgent(AgentKind agent, InstallMethod method)
    {
        if (!File.Exists(shell.CliPath))
        {
            log.Error("install: missing " + shell.CliPath);
            _ = InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        try
        {
            if (Start(Terminals().ForInstall(new InstallRequest(agent, method, Host.HomeDirectory()), shell.CliPath), T.LaunchError))
            {
                log.Info($"install: {AgentKinds.Code(agent)} with {InstallPlans.Code(method)}");
            }
        }
        catch (ArgumentException error)
        {
            log.Error($"install: bad request for {AgentKinds.Code(agent)}", error);
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    public SwitchPlan PlanUninstall(AgentInstall install) =>
        UninstallPlans.For(install, Versions.Environment, tool => _demoVersions is not null ? tool : Versions.FindTool(tool, install.Executable));

    public async Task UninstallAsync(AgentInstall install)
    {
        if (!File.Exists(shell.CliPath))
        {
            log.Error("uninstall: missing " + shell.CliPath);
            await InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        var name = AgentKinds.DisplayName(install.Agent);
        if (!await ConfirmAsync(T.FormatWith(T.UninstallTitle, name), T.FormatWith(T.UninstallText, name, install.Executable), T.UninstallConfirm))
        {
            return;
        }

        try
        {
            if (Start(Terminals().ForUninstall(new UninstallRequest(install.Agent, install.Executable, Host.HomeDirectory()), shell.CliPath), T.LaunchError))
            {
                log.Info($"uninstall: {AgentKinds.Code(install.Agent)} {install.Method} {install.Executable}");
            }
        }
        catch (ArgumentException error)
        {
            log.Error($"uninstall: bad request for {AgentKinds.Code(install.Agent)}", error);
            await InfoAsync(T.LaunchError, error.Message);
        }
    }

    public void SwitchVersion(AgentInstall install, string version)
    {
        if (!File.Exists(shell.CliPath))
        {
            log.Error("switch: missing " + shell.CliPath);
            _ = InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        try
        {
            var request = new SwitchRequest(install.Agent, install.Executable, version, Host.HomeDirectory());
            if (!Start(Terminals().ForSwitch(request, shell.CliPath), T.LaunchError))
            {
                return;
            }

            log.Info($"switch: {AgentKinds.Code(install.Agent)} {install.Method} {install.Version} -> {version}");
            if (state.Config.Versions.For(install.Agent).Pinned is not null)
            {
                PinVersion(install.Agent, version);
            }
        }
        catch (ArgumentException error)
        {
            log.Error($"switch: bad request for {AgentKinds.Code(install.Agent)}", error);
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    /// <summary>
    /// A tile's "Configuration" menu: the subscription's own configuration (an id, <see cref="AgentLaunchConfigs.NoneChoice"/>,
    /// or null to follow the agent's default), saved at once.
    /// </summary>
    public void SetSubscriptionConfig(AgentKind agent, string accountId, string? choice)
    {
        var configs = state.Config.LaunchConfigs;
        var updated = configs.With(agent, configs.For(agent).WithSubscription(accountId, choice));
        if (updated == configs)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { LaunchConfigs = updated });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the launch configuration", error);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    public void PinVersion(AgentKind agent, string version) =>
        SaveVersionPref(agent, state.Config.Versions.For(agent) with { Pinned = SemanticVersion.Parse(version)?.ToString() });

    /// <summary>Startup: one scan on a background thread, written to the log.</summary>
    public void ScanAtStartup()
    {
        try
        {
            foreach (var line in ScanVersions().LogLines())
            {
                log.Info("versions: " + line);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("versions: the startup scan failed", error);
        }
    }

    /// <summary>
    /// OK / Apply: each drafted freeze written to its agent's files on a background thread (a user variable on Windows
    /// broadcasts WM_SETTINGCHANGE to every window, which can take seconds), then the version it froze at kept in config.json.
    /// </summary>
    public async Task ApplyFreezesAsync(VersionChoices choices)
    {
        foreach (var (agent, frozen) in choices.Freezes)
        {
            try
            {
                var config = state.Config;
                var tray = await Task.Run(() =>
                {
                    Versions.Freeze.Set(agent, frozen);
                    lock (_scanLock)
                    {
                        return AgentVersions.Chosen(Versions.Scanner.Scan(agent), config);
                    }
                });
                SaveVersionPref(agent, state.Config.Versions.For(agent) with { Pinned = frozen ? tray?.Version : null });
                log.Info($"versions: {AgentKinds.Code(agent)} updates {(frozen ? "frozen at " + (tray?.Version ?? "?") : "thawed")}");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException or PlatformNotSupportedException)
            {
                log.Error($"versions: could not {(frozen ? "freeze" : "thaw")} {AgentKinds.Code(agent)}", error);
                _ = InfoAsync(T.ActionError, error.Message);
            }
        }
    }

    private void SaveVersionPref(AgentKind agent, AgentVersionPref pref)
    {
        if (state.Config.Versions.For(agent) == pref)
        {
            return;
        }

        try
        {
            state.UpdateConfig(state.Config with { Versions = state.Config.Versions.With(agent, pref) });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("config: could not save the agent versions", error);
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }
}
