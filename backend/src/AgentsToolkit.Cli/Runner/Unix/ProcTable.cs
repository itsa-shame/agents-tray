using System.Globalization;

namespace AgentsToolkit.Cli.Runner.Unix;

/// <summary>
///     Linux's process table from <c>/proc</c> itself, so the runner needs no <c>ps</c> (a slim server image has no
///     procps): every <c>/proc/&lt;pid&gt;/stat</c> (pid, command, state, parent, process group), and a process's terminal
///     from where its stdin points.
/// </summary>
internal static class ProcTable
{
    public const string Root = "/proc";

    /// <summary>Whether this system has the table (Linux).</summary>
    public static bool IsHere(string root = Root)
    {
        return File.Exists(Path.Combine(root, "self", "stat"));
    }

    /// <summary>Every process that could be read; one that ended meanwhile is left out.</summary>
    public static IReadOnlyList<ProcessRow> Read(string root = Root)
    {
        var rows = new List<ProcessRow>();
        IEnumerable<string> folders;
        try
        {
            folders = Directory.EnumerateDirectories(root);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return rows;
        }

        foreach (var folder in folders)
        {
            if (!int.TryParse(Path.GetFileName(folder), NumberStyles.None, CultureInfo.InvariantCulture, out _)) continue;

            try
            {
                if (Parse(File.ReadAllText(Path.Combine(folder, "stat"))) is { } row) rows.Add(row);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // The process ended between the listing and the read.
            }
        }

        return rows;
    }

    /// <summary>
    ///     "1234 (name with spaces) S 1200 1234 …": the pid, the command between the first '(' and the last ')', then the
    ///     state, the parent and the process group; null when the line is not of that shape.
    /// </summary>
    public static ProcessRow? Parse(string stat)
    {
        var open = stat.IndexOf('(');
        var close = stat.LastIndexOf(')');
        if (open <= 0 || close < open) return null;

        var fields = stat[(close + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length >= 3 && Number(stat[..open].Trim()) is { } pid && Number(fields[1]) is { } parent &&
               Number(fields[2]) is { } group
            ? new ProcessRow(pid, parent, group, stat[(open + 1)..close])
            : null;
    }

    /// <summary>The terminal the process's stdin is (<c>/dev/pts/2</c>); null without one.</summary>
    public static string? TtyOf(int pid, string root = Root)
    {
        try
        {
            var target = new FileInfo(Path.Combine(root, pid.ToString(CultureInfo.InvariantCulture), "fd", "0")).LinkTarget;
            return target is not null && (target.StartsWith("/dev/pts/", StringComparison.Ordinal) ||
                                          target.StartsWith("/dev/tty", StringComparison.Ordinal))
                ? target
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static int? Number(string text)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
    }
}
