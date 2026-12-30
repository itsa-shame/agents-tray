using AgentsToolkit.MachineHost.Local;

namespace AgentsToolkit.MachineHost;

/// <summary>
///     One machine as a backend asks it (docs/protocol/README.md, Machines): what belongs to a machine (its published
///     state, its sessions, its subscriptions, its agents' installs, its own settings, what its terminals would run, the
///     copies it keeps of another computer's folders) is asked of the machine the same way, whether it is this computer
///     (<see cref="LocalMachineHost" />: Core's services in this process) or a server reached through its link. A call
///     names no machine: the host is one. A machine answers about itself, so its values carry no machine id; the backend
///     that reaches a server stamps what comes from it.
/// </summary>
public interface IMachineHost
{
    IMachineState State { get; }

    IMachineScans Scans { get; }

    IMachineSessions Sessions { get; }

    IMachineSubscriptions Subscriptions { get; }

    IMachineInstallations Installations { get; }

    IMachineSettings Settings { get; }

    IMachineCommands Commands { get; }

    IMachineCopies Copies { get; }

    IMachineMemory Memory { get; }

    IMachineToolkit Toolkit { get; }

    IMachineLaunches Launches { get; }
}
