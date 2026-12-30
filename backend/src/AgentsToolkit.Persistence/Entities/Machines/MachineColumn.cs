using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Persistence.Entities.Machines;

/// <summary>
///     The machine column of the rows a server's subscription or session may have (tile looks, launch methods, default
///     subscriptions, pins; schema 5): <see cref="MachineIds.Local" /> for this computer, which every row written before
///     there were servers became, else a server's id. It is part of those rows' keys, so it is never null.
/// </summary>
internal static class MachineColumn
{
    public static string Of(string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? MachineIds.Local : machineId!;
    }

    /// <summary>The column read back: null for this computer, the server's id, or false when it names neither.</summary>
    public static bool TryRead(string column, out string? machineId)
    {
        machineId = column == MachineIds.Local ? null : column;
        return column == MachineIds.Local || MachineIds.IsServerId(column);
    }
}
