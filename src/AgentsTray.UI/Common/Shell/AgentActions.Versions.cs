using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Services.Settings.Helpers;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Common.Shell;

/// <summary>
///     The versions page's actions: scans (one at a time, on a background thread), the version feeds, a switch in a
///     terminal (<c>agents-tray-cli switch</c>), and the freeze written on OK / Apply with the version it was frozen at.
/// </summary>
public sealed partial class AgentActions
{
    public Task<VersionsSnapshot> ScanVersionsAsync()
    {
        return Task.Run(ScanVersions);
    }

    /// <summary>Fetched off the UI thread: the Codex tag list is large enough to parse there.</summary>
    public Task<AgentFeed> VersionFeedAsync(AgentKind agent, bool refresh)
    {
        return Task.Run(() => installations.FeedAsync(agent, refresh, CancellationToken.None));
    }

    public AgentFeed? CachedVersionFeed(AgentKind agent)
    {
        return installations.CachedFeed(agent);
    }

    public SwitchPlan PlanSwitch(AgentInstall install, string version)
    {
        return installations.PlanSwitch(install, version);
    }

    public IReadOnlyList<InstallMethod> InstallMethods(AgentKind agent)
    {
        return installations.InstallMethods(agent);
    }

    public SwitchPlan PlanInstall(AgentKind agent, InstallMethod method)
    {
        return installations.PlanInstall(agent, method);
    }

    public void InstallAgent(AgentKind agent, InstallMethod method)
    {
        Tell(launches.Install(agent, method), T.LaunchError);
    }

    public SwitchPlan PlanUninstall(AgentInstall install)
    {
        return installations.PlanUninstall(install);
    }

    public async Task UninstallAsync(AgentInstall install)
    {
        var name = AgentKinds.DisplayName(install.Agent);
        if (await ConfirmAsync(T.FormatWith(T.UninstallTitle, name),
                T.FormatWith(T.UninstallText, name, install.Executable), T.UninstallConfirm))
            Tell(launches.Uninstall(install), T.LaunchError);
    }

    public void SwitchVersion(AgentInstall install, string version)
    {
        if (Tell(launches.Switch(install, version), T.LaunchError) &&
            settings.Config.Versions.For(install.Agent).Pinned is not null)
            PinVersion(install.Agent, version);
    }

    public void PinVersion(AgentKind agent, string version)
    {
        SaveVersionPref(agent,
            settings.Config.Versions.For(agent) with { Pinned = SemanticVersion.Parse(version)?.ToString() });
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
                var config = settings.Config;
                var tray = await Task.Run(() =>
                {
                    installations.SetFreeze(agent, frozen);
                    return installations.Scan(agent).Chosen(config);
                });
                SaveVersionPref(agent,
                    settings.Config.Versions.For(agent) with { Pinned = frozen ? tray?.Version : null });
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

    /// <summary>Every install and freeze state (the service keeps scans from overlapping).</summary>
    public VersionsSnapshot ScanVersions()
    {
        return installations.Snapshot();
    }

    /// <summary>
    ///     A tile's "Configuration" menu: the subscription's own configuration (an id,
    ///     <see cref="AgentLaunchConfigs.NoneChoice" />,
    ///     or null to follow the agent's default), saved at once.
    /// </summary>
    public void SetSubscriptionConfig(AgentKind agent, string accountId, string? choice)
    {
        Change(() => settings.SetSubscriptionConfig(agent, accountId, choice));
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
        Change(() => settings.SetVersionPref(agent, pref));
    }
}