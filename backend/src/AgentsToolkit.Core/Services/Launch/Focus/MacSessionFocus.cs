using System.Globalization;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Focus;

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