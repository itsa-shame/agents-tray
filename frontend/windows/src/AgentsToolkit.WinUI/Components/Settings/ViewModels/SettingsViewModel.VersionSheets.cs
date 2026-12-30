using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Versions;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The Installations page's sheets (docs/settings-sheets/PLAN.md): Install… for an agent without installs, Switch
///     version… and Uninstall… for the selected install. Each runs what the page ran (a terminal on the machine shown)
///     and waits for the page's own scan, every few seconds while the settings are open, to show the result.
/// </summary>
public sealed partial class SettingsViewModel
{
    private void OpenVersionsSheet(VersionsSheetKind kind)
    {
        if (_versionsModel is not { } model) return;

        var agent = ShownVersionAgent;
        var name = AgentKinds.DisplayName(agent);
        CloseSheet();
        switch (kind)
        {
            case VersionsSheetKind.Install when HasNoInstallRows:
                OpenSheet(new VersionsSheetViewModel(kind, T, t => Texts.Fill(t.InstallSheetTitle, name),
                    () => VersionsView.CanInstall, () => RunInstall(agent)));
                break;
            case VersionsSheetKind.Switch when model.Selected is { } install:
                OpenSheet(new VersionsSheetViewModel(kind, T, t => Texts.Fill(t.SwitchSheetTitle, name),
                    () => VersionsView.CanSwitch, () => RunSwitch(install), install.Executable));
                break;
            case VersionsSheetKind.Uninstall when model.Selected is { } install:
                OpenSheet(new VersionsSheetViewModel(kind, T, t => Texts.Fill(t.UninstallTitle, name),
                    () => VersionsView.CanUninstall, () => RunUninstall(install),
                    T.FormatWith(T.UninstallText, name, install.Executable)));
                break;
        }
    }

    /// <summary>A terminal installs the agent with the picked method; done once the scan finds an install of it.</summary>
    private Func<string?> RunInstall(AgentKind agent)
    {
        if (_versionsModel is { InstallMethod: { } method, View.CanInstall: true })
            _actions.InstallAgent(ShownVersionMachine, agent, method);
        return () => _snapshot.For(agent).Default is { } found
            ? Texts.Fill(T.VersionsInstalled, AgentKinds.DisplayName(agent), found.Version ?? "")
            : null;
    }

    /// <summary>A terminal moves the install to the picked version; done once the scan shows that version there.</summary>
    private Func<string?> RunSwitch(AgentInstall install)
    {
        if (_versionsModel is not { Target: { } target, View.CanSwitch: true }) return () => null;

        _actions.SwitchVersion(install, target);
        return () => _snapshot.For(install.Agent).Find(install.Executable) is { } now && SameVersion(now.Version, target)
            ? Texts.Fill(T.VersionsSwitched, AgentKinds.DisplayName(install.Agent), target)
            : null;
    }

    /// <summary>A terminal removes the install; done once the scan no longer finds it.</summary>
    private Func<string?> RunUninstall(AgentInstall install)
    {
        if (!VersionsView.CanUninstall) return () => null;

        _ = _actions.UninstallAsync(install);
        return () => _snapshot.For(install.Agent).Find(install.Executable) is null
            ? Texts.Fill(T.VersionsUninstalled, AgentKinds.DisplayName(install.Agent), install.Executable)
            : null;
    }

    private static bool SameVersion(string? found, string target)
    {
        return found == target ||
               (SemanticVersion.Parse(found) is { } have && SemanticVersion.Parse(target) is { } want && have == want);
    }
}
