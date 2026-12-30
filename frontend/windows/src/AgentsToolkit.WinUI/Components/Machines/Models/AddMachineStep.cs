namespace AgentsToolkit.WinUI.Components.Machines.Models;

/// <summary>The Add machine window's steps, in order (docs/remote-agents/ui.md, Add machine).</summary>
public enum AddMachineStep
{
    /// <summary>Address, port, login and how it signs in.</summary>
    Server,

    /// <summary>The server's host key, shown for the user to confirm.</summary>
    HostKey,

    /// <summary>The name in the tray, the key the agents' account gets, the agents to install, decision 22's note.</summary>
    Access,

    /// <summary>The probe's findings, a refusal, or a server part there already (decision 20).</summary>
    Check,

    /// <summary>The setup's steps as they run; how it ended.</summary>
    Install
}
