namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>What an Installations sheet does (docs/settings-sheets/PLAN.md).</summary>
public enum VersionsSheetKind
{
    /// <summary>Installs the agent, which has no install on the machine shown.</summary>
    Install,

    /// <summary>Moves the selected install to another version.</summary>
    Switch,

    /// <summary>Removes the selected install.</summary>
    Uninstall
}
