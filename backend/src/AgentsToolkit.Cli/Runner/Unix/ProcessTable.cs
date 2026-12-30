using System.Globalization;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Focus;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Cli.Runner.Unix;

/// <summary>
///     Every process on macOS and Linux (pid, parent, process group, command name), and a process's terminal: on Linux
///     from <c>/proc</c> (<see cref="ProcTable" />: a server may have no <c>ps</c>), on macOS as ps lists them.
/// </summary>
internal static class ProcessTable
{
    public const string Ps = "/bin/ps";

    /// <summary>The processes now; empty when they cannot be read.</summary>
    public static IReadOnlyList<ProcessRow> Read(ICommandRunner commands)
    {
        if (ProcTable.IsHere()) return ProcTable.Read();

        var result = commands.Run(ProcessStartSpec.Of(Ps, "-A", "-o", "pid=,ppid=,pgid=,comm="));
        return result.Succeeded ? Parse(result.Output) : [];
    }

    /// <summary>Lines of three numbers and the command (which may hold spaces); anything else is skipped.</summary>
    public static IReadOnlyList<ProcessRow> Parse(string output)
    {
        var rows = new List<ProcessRow>();
        foreach (var line in output.Split('\n'))
        {
            var fields = line.Split((char[]?)null, 4, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 3 && Number(fields[0]) is { } pid && Number(fields[1]) is { } parent &&
                Number(fields[2]) is { } group)
                rows.Add(new ProcessRow(pid, parent, group, fields.Length == 4 ? fields[3].Trim() : ""));
        }

        return rows;
    }

    /// <summary>The process's terminal device (<c>/dev/ttys003</c>, <c>/dev/pts/2</c>); null without one.</summary>
    public static string? TtyOf(ICommandRunner commands, int pid)
    {
        if (ProcTable.IsHere()) return ProcTable.TtyOf(pid);

        var result = commands.Run(MacSessionFocus.TtyQuery(pid));
        return result.Succeeded ? MacSessionFocus.ParseTty(result.Output) : null;
    }

    private static int? Number(string text)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
    }
}
