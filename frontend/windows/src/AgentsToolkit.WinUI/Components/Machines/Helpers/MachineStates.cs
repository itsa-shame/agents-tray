using System.Globalization;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.Helpers;

/// <summary>
///     What the screens say about a machine's link (docs/protocol/types.md, MachineConnection): the state in a word, the
///     problem with what to do and when the backend tries again, the address as ssh would name it. This computer is always
///     there. The same rules in the three clients.
/// </summary>
public static class MachineStates
{
    private const string None = "—";

    /// <summary>The table's state column: a dash for this computer, else how the link stands.</summary>
    public static string StateText(Machine machine, Texts texts)
    {
        return machine.IsLocal ? None : texts.ConnectionState(machine.Connection?.State);
    }

    /// <summary>A launch, a sign-in or a call can reach the machine now: this computer, or a connected server.</summary>
    public static bool IsAvailable(Machine? machine)
    {
        return machine is null || machine.IsLocal || machine.Connection?.IsConnected == true;
    }

    /// <summary>The server part is of another build or protocol: Update is what helps.</summary>
    public static bool NeedsUpdate(Machine machine)
    {
        return machine.Connection?.State == MachineConnectionState.NeedsUpdate;
    }

    /// <summary>
    ///     Why the server is not connected, with what to do and when the backend tries again ("… (tries again at
    ///     12:03:50)"); null while it is connected or connecting, and for this computer.
    /// </summary>
    public static string? ProblemText(Machine machine, Texts texts, TimeZoneInfo zone)
    {
        if (machine.IsLocal || machine.Connection is not { } connection) return null;
        if (connection.State is MachineConnectionState.Connected or MachineConnectionState.Connecting) return null;

        var problem = connection.Problem ?? (connection.State == MachineConnectionState.NeedsUpdate
            ? ServerProblem.OtherBuild
            : ServerProblem.Failed);
        var text = texts.ProblemText(problem, connection.Build);
        return connection.RetryAt is { } retry
            ? $"{text} ({Texts.Fill(texts.RetryAt, Clock(retry, zone))})"
            : text;
    }

    /// <summary>
    ///     The short reason a server's tile is unavailable, for "New agent"'s tooltip: "build box is not connected:
    ///     unreachable".
    /// </summary>
    public static string UnavailableText(Machine machine, Texts texts)
    {
        return Texts.Fill(texts.MachineNotConnected, machine.Name, texts.ConnectionState(machine.Connection?.State));
    }

    /// <summary>
    ///     What a page about a server says while it is not connected: "build box is not connected: unreachable" and why;
    ///     empty while it is available.
    /// </summary>
    public static string Note(Machine server, Texts texts, TimeZoneInfo zone)
    {
        if (IsAvailable(server)) return "";

        var note = UnavailableText(server, texts);
        return ProblemText(server, texts, zone) is { } problem ? $"{note}. {problem}" : note;
    }

    /// <summary>
    ///     A server's part of the shared memory in a line (docs/protocol/types.md, MachineMemory): connected with the
    ///     store's build, linked while the store does not answer there, not connected, or nothing of it there; with
    ///     why the last step failed when one did. A dash for this computer and before the server's first answer.
    /// </summary>
    public static string MemoryText(Machine machine, Texts texts)
    {
        if (machine.IsLocal || machine.Memory is not { } memory) return None;

        var text = memory switch
        {
            { Connected: true, Reachable: true } => Texts.Fill(texts.MachineMemoryConnected, memory.Version ?? "?"),
            { Connected: true } => texts.MachineMemoryUnreachable,
            { Version: not null } => texts.MachineMemoryOff,
            _ => texts.MachineMemoryNone
        };
        return memory.Error is { Length: > 0 } error ? $"{text}. {error}" : text;
    }

    /// <summary>The address as ssh names it: <c>user@host</c>, with <c>:port</c> when it is not 22; empty for none.</summary>
    public static string Address(SshEndpoint? endpoint)
    {
        if (endpoint is null) return "";

        var host = endpoint.Address.Contains(':') ? $"[{endpoint.Address}]" : endpoint.Address;
        var port = endpoint.Port == SshEndpoint.DefaultPort
            ? ""
            : ":" + endpoint.Port.ToString(CultureInfo.InvariantCulture);
        return $"{endpoint.User}@{host}{port}";
    }

    /// <summary>The time of day in the user's zone, as a clock shows it.</summary>
    public static string Clock(DateTimeOffset at, TimeZoneInfo zone)
    {
        return TimeZoneInfo.ConvertTime(at, zone).ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
