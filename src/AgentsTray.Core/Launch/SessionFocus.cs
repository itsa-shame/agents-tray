using System.Globalization;
using System.Text.Json;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Launch;

/// <summary>
///     macOS: the session's terminal is found by the tty of the claude process; Terminal.app and iTerm2
///     expose the tty of each tab through AppleScript. Each script runs only when its app is installed,
///     because AppleScript resolves application names when it compiles the script.
/// </summary>
public static class MacSessionFocus
{
    public const string ITermBundle = "/Applications/iTerm.app";

    private static readonly string[] TerminalScript =
    [
        "on run argv",
        "set targetTty to item 1 of argv",
        "if application \"Terminal\" is not running then return \"missing\"",
        "tell application \"Terminal\"",
        "repeat with w in windows",
        "repeat with t in tabs of w",
        "if tty of t is targetTty then",
        "set selected of t to true",
        "set index of w to 1",
        "activate",
        "return \"ok\"",
        "end if",
        "end repeat",
        "end repeat",
        "end tell",
        "return \"missing\"",
        "end run"
    ];

    private static readonly string[] ITermScript =
    [
        "on run argv",
        "set targetTty to item 1 of argv",
        "if application \"iTerm2\" is not running then return \"missing\"",
        "tell application \"iTerm2\"",
        "repeat with w in windows",
        "repeat with t in tabs of w",
        "repeat with s in sessions of t",
        "if tty of s is targetTty then",
        "select w",
        "tell t to select",
        "tell s to select",
        "activate",
        "return \"ok\"",
        "end if",
        "end repeat",
        "end repeat",
        "end repeat",
        "end tell",
        "return \"missing\"",
        "end run"
    ];

    public static ProcessStartSpec TtyQuery(int pid)
    {
        return ProcessStartSpec.Of("/bin/ps", "-o", "tty=", "-p", pid.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>"ttys003" → "/dev/ttys003"; a process without a terminal prints "??".</summary>
    public static string? ParseTty(string psOutput)
    {
        var name = psOutput.Trim();
        if (name.Length == 0 || name.Contains('?', StringComparison.Ordinal) ||
            !name.All(c => char.IsAsciiLetterOrDigit(c) || c == '/')) return null;

        return name.StartsWith("/dev/", StringComparison.Ordinal) ? name : "/dev/" + name;
    }

    public static ProcessStartSpec TerminalFocus(string tty)
    {
        return Osa(TerminalScript, tty);
    }

    public static ProcessStartSpec ITermFocus(string tty)
    {
        return Osa(ITermScript, tty);
    }

    /// <summary>Finds and raises the tab of <paramref name="pid" />; false when no supported terminal hosts it.</summary>
    public static bool Focus(int pid, ICommandRunner runner, Func<string, bool> directoryExists)
    {
        var query = runner.Run(TtyQuery(pid));
        if (!query.Succeeded || ParseTty(query.Output) is not { } tty) return false;

        if (IsOk(runner.Run(TerminalFocus(tty)))) return true;

        return directoryExists(ITermBundle) && IsOk(runner.Run(ITermFocus(tty)));
    }

    private static bool IsOk(CommandResult result)
    {
        return result.Succeeded && result.Output.Trim() == "ok";
    }

    private static ProcessStartSpec Osa(IEnumerable<string> script, string tty)
    {
        return new ProcessStartSpec(
            MacTerminalCommands.OsaScript, [.. script.SelectMany(line => new[] { "-e", line }), tty],
            ProcessStartSpec.NoEnvironment, null);
    }
}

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