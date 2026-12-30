using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.WinUI.Components.Card.Helpers;

/// <summary>
///     Where a finished session of a server ran, as Recent and the history show it: the server's name and the local
///     folder its copy is of. A session resumes through that local folder, as a new agent starts there; its server path
///     alone is not a folder on this computer.
/// </summary>
public sealed record RecentPlaces(IReadOnlyList<FolderState> Folders, IReadOnlyList<Machine> Machines)
{
    public static readonly RecentPlaces None = new([], []);

    /// <summary>The mapping whose server copy is the session's folder; null for this computer's sessions or none left.</summary>
    public FolderState? MappingOf(RecentSession session)
    {
        return MachineIds.IsLocal(session.MachineId)
            ? null
            : Folders.FirstOrDefault(folder => folder.MachineId == session.MachineId && folder.ServerFolder == session.Cwd);
    }

    /// <summary>The server's name; empty for this computer, the id while the machine is not known yet.</summary>
    public string MachineName(string? machineId)
    {
        return MachineIds.IsLocal(machineId)
            ? ""
            : Machines.FirstOrDefault(machine => machine.Id == machineId)?.Name ?? machineId!;
    }
}
