using System.Globalization;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Focus;

/// <summary>
///     Linux under Hyprland: the window that hosts the session belongs to one of
///     the claude process's ancestors (the terminal emulator); hyprctl lists the windows with their pids
///     and focuses one by pid. Other desktops offer no portable way to raise another app's window.
/// </summary>
public static class LinuxSessionFocus
{
    public const string HyprlandVariable = "HYPRLAND_INSTANCE_SIGNATURE";
    private const int MaxDepth = 32;

    public static ProcessStartSpec ListWindows()
    {
        return ProcessStartSpec.Of("hyprctl", "clients", "-j");
    }

    public static ProcessStartSpec FocusWindow(int pid)
    {
        return ProcessStartSpec.Of("hyprctl", "dispatch", "focuswindow",
            "pid:" + pid.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>The pids of the windows in <c>hyprctl clients -j</c>.</summary>
    public static IReadOnlySet<int> WindowPids(string json)
    {
        using var document = JsonRead.TryParse(json);
        if (document is null || document.RootElement.ValueKind != JsonValueKind.Array) return new HashSet<int>();

        return document.RootElement.EnumerateArray()
            .Select(window => window.Long("pid"))
            .Where(pid => pid is > 0 and <= int.MaxValue)
            .Select(pid => (int)pid!.Value)
            .ToHashSet();
    }

    /// <summary>
    ///     The parent pid from the text of /proc/&lt;pid&gt;/stat ("pid (comm) state ppid …"; comm may hold spaces and
    ///     parentheses).
    /// </summary>
    public static int? ParentFromStat(string stat)
    {
        var close = stat.LastIndexOf(')');
        if (close < 0) return null;

        var fields = stat[(close + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length > 1 &&
               int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var parent) && parent > 0
            ? parent
            : null;
    }

    /// <summary>The nearest ancestor of <paramref name="pid" /> (or the pid itself) that owns a window.</summary>
    public static int? WindowOwner(int pid, IReadOnlySet<int> windowPids, Func<int, int?> parentOf)
    {
        var current = pid;
        for (var depth = 0; depth < MaxDepth; depth++)
        {
            if (windowPids.Contains(current)) return current;

            if (parentOf(current) is not { } parent || parent <= 1 || parent == current) return null;

            current = parent;
        }

        return null;
    }

    public static bool Focus(int pid, ICommandRunner runner, Func<int, int?> parentOf)
    {
        var listed = runner.Run(ListWindows());
        if (!listed.Succeeded || WindowOwner(pid, WindowPids(listed.Output), parentOf) is not { } owner) return false;

        var focused = runner.Run(FocusWindow(owner));
        return focused.Succeeded && focused.Output.Trim() is "ok" or "";
    }

    public static int? ReadParent(int pid)
    {
        try
        {
            return ParentFromStat(File.ReadAllText($"/proc/{pid.ToString(CultureInfo.InvariantCulture)}/stat"));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}