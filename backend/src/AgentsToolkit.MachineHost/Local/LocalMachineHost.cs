namespace AgentsToolkit.MachineHost.Local;

/// <summary>
///     This machine's side of the contract: Core's services in this process. A change is made on the caller's thread,
///     saved before it is published (the handlers of Changed see it there); reads, scans and file copies run off it.
///     Core's failures come as <see cref="Protocol.BackendException" />.
/// </summary>
public sealed record LocalMachineHost(
    IMachineState State,
    IMachineScans Scans,
    IMachineSessions Sessions,
    IMachineSubscriptions Subscriptions,
    IMachineInstallations Installations,
    IMachineSettings Settings,
    IMachineCommands Commands,
    IMachineCopies Copies,
    IMachineMemory Memory,
    IMachineToolkit Toolkit,
    IMachineLaunches Launches) : IMachineHost;
