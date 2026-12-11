using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Versions;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     The Installations page's actions: scans, version lists, what a switch, install or uninstall would run, the
///     terminals that run them, the update freeze and the pinned version.
/// </summary>
public sealed partial class AgentActions
{
    public Task<VersionsSnapshot> ScanVersionsAsync()
    {
        return backend.Installations.SnapshotAsync(MachineIds.Local);
    }

    public Task<AgentFeed> VersionFeedAsync(AgentKind agent, bool refresh)
    {
        return backend.Installations.FeedAsync(MachineIds.Local, agent, refresh);
    }

    public Task<AgentFeed?> CachedVersionFeedAsync(AgentKind agent)
    {
        return backend.Installations.CachedFeedAsync(MachineIds.Local, agent);
    }

    public Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version)
    {
        return backend.Installations.PlanSwitchAsync(install, version);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent)
    {
        return backend.Installations.InstallMethodsAsync(MachineIds.Local, agent);
    }

    public Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method)
    {
        return backend.Installations.PlanInstallAsync(MachineIds.Local, agent, method);
    }

    /// <summary>A terminal installing the agent by the method: the CLI plans the command again and runs it.</summary>
    public void InstallAgent(AgentKind agent, InstallMethod method)
    {
        _ = TellAsync(backend.Launch.InstallAsync(MachineIds.Local, agent, method), T.LaunchError);
    }

    public Task<SwitchPlan> PlanUninstallAsync(AgentInstall install)
    {
        return backend.Installations.PlanUninstallAsync(install);
    }

    /// <summary>After a question, a terminal removing the install: the CLI scans again and removes only what it finds.</summary>
    public async Task UninstallAsync(AgentInstall install)
    {
        var name = AgentKinds.DisplayName(install.Agent);
        if (await ConfirmAsync(T.FormatWith(T.UninstallTitle, name),
                T.FormatWith(T.UninstallText, name, install.Executable), T.UninstallConfirm))
            await TellAsync(backend.Launch.UninstallAsync(install), T.LaunchError);
    }

    /// <summary>A terminal moving the install to the version; a pinned version follows it once the terminal opened.</summary>
    public void SwitchVersion(AgentInstall install, string version)
    {
        _ = SwitchVersionAsync(install, version);
    }

    /// <summary>The version the tray keeps the agent at (agent_versions.pinned).</summary>
    public void PinVersion(AgentKind agent, string version)
    {
        SaveVersionPref(agent,
            State.Config.Versions.For(agent) with { Pinned = SemanticVersion.Parse(version)?.ToString() });
    }

    /// <summary>
    ///     Freezes or thaws each agent's own updates, then pins the version of the install the tray uses (a freeze) or
    ///     lets it go (a thaw).
    /// </summary>
    public async Task ApplyFreezesAsync(VersionChoices choices)
    {
        foreach (var (agent, frozen) in choices.Freezes)
            try
            {
                var installs = await backend.Installations.SetFreezeAsync(MachineIds.Local, agent, frozen);
                var tray = installs.Chosen(State.Config);
                SaveVersionPref(agent,
                    State.Config.Versions.For(agent) with { Pinned = frozen ? tray?.Version : null });
                _logger.LogInformation("versions: {Agent} updates {State}", AgentKinds.Code(agent),
                    frozen ? "frozen at " + (tray?.Version ?? "?") : "thawed");
            }
            catch (BackendException error)
            {
                _logger.LogError(error, "versions: could not {Change} {Agent}", frozen ? "freeze" : "thaw",
                    AgentKinds.Code(agent));
                _ = InfoAsync(T.ActionError, error.Message);
            }
    }

    /// <summary>
    ///     A tile's "Configuration": its own choice of its agent's launch configurations (a server's subscription chooses
    ///     among the server's, saved there).
    /// </summary>
    public void SetSubscriptionConfig(string? machineId, AgentKind agent, string accountId, string? choice)
    {
        Change(() => backend.Settings.SetSubscriptionConfigAsync(machineId, agent, accountId, choice));
    }

    private async Task SwitchVersionAsync(AgentInstall install, string version)
    {
        if (await TellAsync(backend.Launch.SwitchAsync(install, version), T.LaunchError) &&
            State.Config.Versions.For(install.Agent).Pinned is not null)
            PinVersion(install.Agent, version);
    }

    private void SaveVersionPref(AgentKind agent, AgentVersionPref pref)
    {
        Change(() => backend.Settings.SetVersionPrefAsync(MachineIds.Local, agent, pref));
    }
}
