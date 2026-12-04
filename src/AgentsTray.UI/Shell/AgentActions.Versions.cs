using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Shell;

/// <summary>
///     The versions page's actions: scans (one at a time, on a background thread), the version feeds, a switch in a
///     terminal (<c>agents-tray-cli switch</c>), and the freeze written on OK / Apply with the version it was frozen at.
/// </summary>
public sealed partial class AgentActions
{
    private readonly object _scanLock = new();
    private Func<AgentKind, AgentFeed>? _demoFeed;
    private VersionsSnapshot? _demoVersions;
    private AgentVersions? _versions;

    /// <summary>The newest scan, for the card's "installed" check; null before the first.</summary>
    public VersionsSnapshot? LastVersions { get; private set; }

    private AgentVersions Versions =>
        _versions ??= new AgentVersions(state.Paths, () => state.Accounts.Accounts, new HttpText());

    public Task<VersionsSnapshot> ScanVersionsAsync()
    {
        return _demoVersions is { } demo ? Task.FromResult(demo) : Task.Run(ScanVersions);
    }

    /// <summary>Fetched off the UI thread: the Codex tag list is large enough to parse there.</summary>
    public Task<AgentFeed> VersionFeedAsync(AgentKind agent, bool refresh)
    {
        return _demoFeed is { } demo
            ? Task.FromResult(demo(agent))
            : Task.Run(() => Versions.Feeds.GetAsync(agent, refresh, CancellationToken.None));
    }

    public AgentFeed? CachedVersionFeed(AgentKind agent)
    {
        return _demoFeed is { } demo ? demo(agent) : Versions.Feeds.Cached(agent);
    }

    public SwitchPlan PlanSwitch(AgentInstall install, string version)
    {
        return SwitchPlans.For(install, version, shell.Os,
            tool => _demoVersions is not null ? tool : Versions.FindTool(tool, install.Executable));
    }

    public IReadOnlyList<InstallMethod> InstallMethods(AgentKind agent)
    {
        return InstallPlans.Methods(agent, shell.Os);
    }

    public SwitchPlan PlanInstall(AgentKind agent, InstallMethod method)
    {
        return InstallPlans.For(agent, method, shell.Os,
            tool => _demoVersions is not null ? tool : Versions.FindTool(tool, null));
    }

    public void InstallAgent(AgentKind agent, InstallMethod method)
    {
        if (!File.Exists(shell.CliPath))
        {
            _logger.LogError("install: missing {CliPath}", shell.CliPath);
            _ = InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        try
        {
            if (Start(Terminals().ForInstall(new InstallRequest(agent, method, Host.HomeDirectory()), shell.CliPath),
                    T.LaunchError))
                _logger.LogInformation("install: {Agent} with {Method}", AgentKinds.Code(agent),
                    InstallPlans.Code(method));
        }
        catch (ArgumentException error)
        {
            _logger.LogError(error, "install: bad request for {Agent}", AgentKinds.Code(agent));
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    public SwitchPlan PlanUninstall(AgentInstall install)
    {
        return UninstallPlans.For(install, Versions.Environment,
            tool => _demoVersions is not null ? tool : Versions.FindTool(tool, install.Executable));
    }

    public async Task UninstallAsync(AgentInstall install)
    {
        if (!File.Exists(shell.CliPath))
        {
            _logger.LogError("uninstall: missing {CliPath}", shell.CliPath);
            await InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        var name = AgentKinds.DisplayName(install.Agent);
        if (!await ConfirmAsync(T.FormatWith(T.UninstallTitle, name),
                T.FormatWith(T.UninstallText, name, install.Executable), T.UninstallConfirm)) return;

        try
        {
            if (Start(
                    Terminals().ForUninstall(
                        new UninstallRequest(install.Agent, install.Executable, Host.HomeDirectory()), shell.CliPath),
                    T.LaunchError))
                _logger.LogInformation("uninstall: {Agent} {Method} {Executable}", AgentKinds.Code(install.Agent),
                    install.Method, install.Executable);
        }
        catch (ArgumentException error)
        {
            _logger.LogError(error, "uninstall: bad request for {Agent}", AgentKinds.Code(install.Agent));
            await InfoAsync(T.LaunchError, error.Message);
        }
    }

    public void SwitchVersion(AgentInstall install, string version)
    {
        if (!File.Exists(shell.CliPath))
        {
            _logger.LogError("switch: missing {CliPath}", shell.CliPath);
            _ = InfoAsync(T.LaunchError, shell.CliPath);
            return;
        }

        try
        {
            var request = new SwitchRequest(install.Agent, install.Executable, version, Host.HomeDirectory());
            if (!Start(Terminals().ForSwitch(request, shell.CliPath), T.LaunchError)) return;

            _logger.LogInformation("switch: {Agent} {Method} {From} -> {To}", AgentKinds.Code(install.Agent),
                install.Method, install.Version ?? "?", version);
            if (state.Config.Versions.For(install.Agent).Pinned is not null) PinVersion(install.Agent, version);
        }
        catch (ArgumentException error)
        {
            _logger.LogError(error, "switch: bad request for {Agent}", AgentKinds.Code(install.Agent));
            _ = InfoAsync(T.LaunchError, error.Message);
        }
    }

    public void PinVersion(AgentKind agent, string version)
    {
        SaveVersionPref(agent,
            state.Config.Versions.For(agent) with { Pinned = SemanticVersion.Parse(version)?.ToString() });
    }

    /// <summary>
    ///     OK / Apply: each drafted freeze written to its agent's files on a background thread (a user variable on Windows
    ///     broadcasts WM_SETTINGCHANGE to every window, which can take seconds), then the version it froze at kept in
    ///     the settings.
    /// </summary>
    public async Task ApplyFreezesAsync(VersionChoices choices)
    {
        foreach (var (agent, frozen) in choices.Freezes)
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
                SaveVersionPref(agent,
                    state.Config.Versions.For(agent) with { Pinned = frozen ? tray?.Version : null });
                _logger.LogInformation("versions: {Agent} updates {State}", AgentKinds.Code(agent),
                    frozen ? "frozen at " + (tray?.Version ?? "?") : "thawed");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException
                                              or PlatformNotSupportedException)
            {
                _logger.LogError(error, "versions: could not {Change} {Agent}", frozen ? "freeze" : "thaw",
                    AgentKinds.Code(agent));
                _ = InfoAsync(T.ActionError, error.Message);
            }
    }

    /// <summary>Screenshots: the page shows made-up installs and lists; nothing is scanned, fetched or written.</summary>
    public void UseDemoVersions(VersionsSnapshot snapshot, Func<AgentKind, AgentFeed> feed)
    {
        _demoVersions = snapshot;
        _demoFeed = feed;
    }

    /// <summary>Every install and freeze state; the probe's cache is not thread-safe, so scans never overlap.</summary>
    public VersionsSnapshot ScanVersions()
    {
        if (_demoVersions is { } demo) return demo;

        lock (_scanLock)
        {
            var installs = Versions.Scanner.ScanAll();
            var freezes = AgentKinds.All.ToDictionary(agent => agent, agent => Versions.Freeze.State(agent));
            var snapshot = new VersionsSnapshot(installs, freezes);
            LastVersions = snapshot;
            return snapshot;
        }
    }

    /// <summary>
    ///     A tile's "Configuration" menu: the subscription's own configuration (an id,
    ///     <see cref="AgentLaunchConfigs.NoneChoice" />,
    ///     or null to follow the agent's default), saved at once.
    /// </summary>
    public void SetSubscriptionConfig(AgentKind agent, string accountId, string? choice)
    {
        var configs = state.Config.LaunchConfigs;
        var updated = configs.With(agent, configs.For(agent).WithSubscription(accountId, choice));
        if (updated == configs) return;

        try
        {
            state.UpdateConfig(state.Config with { LaunchConfigs = updated });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the launch configuration");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }

    /// <summary>Startup: one scan on a background thread, written to the log.</summary>
    public void ScanAtStartup()
    {
        try
        {
            foreach (var line in ScanVersions().LogLines()) _logger.LogInformation("versions: {Line}", line);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "versions: the startup scan failed");
        }
    }

    private void SaveVersionPref(AgentKind agent, AgentVersionPref pref)
    {
        if (state.Config.Versions.For(agent) == pref) return;

        try
        {
            state.UpdateConfig(state.Config with { Versions = state.Config.Versions.With(agent, pref) });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(error, "config: could not save the agent versions");
            _ = InfoAsync(T.ActionError, error.Message);
        }
    }
}