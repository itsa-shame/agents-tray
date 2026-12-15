using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Focus;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Terminals;

/// <summary>
///     macOS Terminal.app through AppleScript. The shell command travels as an argument of the script's
///     run handler (no AppleScript quoting), and every value in it is single-quoted for the shell.
///     Terminal.app always opens a new window for <c>do script</c>, and types the command into its new shell: the
///     command starts by clearing the screen and its scrollback (<see cref="ClearScreen" />).
/// </summary>
public sealed class MacTerminalCommands : ITerminalCommands
{
    public const string OsaScript = "/usr/bin/osascript";

    /// <summary>macOS's open: an app with arguments (<c>open -na &lt;app&gt; --args …</c>), a folder in an app.</summary>
    public const string Open = "/usr/bin/open";

    /// <summary>When claude is not found in the usual places the login shell's PATH resolves it.</summary>
    public const string BareClaude = "claude";

    /// <summary>
    ///     Cursor home, screen and scrollback cleared: login's "Last login" line and the typed command, which the window
    ///     shows twice (echoed while the shell starts, then after its prompt), go before the tool's first line.
    /// </summary>
    public const string ClearScreen = @"printf '\033[H\033[2J\033[3J'";

    private static readonly string[] Script =
    [
        "on run argv",
        "tell application \"Terminal\"",
        "activate",
        "do script (item 1 of argv)",
        "end tell",
        "end run"
    ];

    /// <summary>
    ///     The same, then the window closes once nothing runs in it any more (checked every second): Terminal's default
    ///     profile keeps a window whose command ended ("[Process completed]"), while a switch or an install ends with "Press
    ///     Enter to close this window", as Windows Terminal and Linux terminals do. A window closed earlier (by hand, or by a
    ///     profile that closes it) ends the wait without a word. An agent's window closes when its run ends with 0 (the
    ///     backend, told by the runner: <see cref="CloseWhenDone" />) and stays after a failure; setup-token keeps its window:
    ///     its last output matters.
    /// </summary>
    private static readonly string[] ScriptClosingWhenDone =
    [
        "on run argv",
        "tell application \"Terminal\"",
        "activate",
        "set t to do script (item 1 of argv)",
        "set w to id of front window",
        "end tell",
        "try",
        "repeat",
        "delay 1",
        "tell application \"Terminal\" to set n to count of (processes of t)",
        "if n is 0 then exit repeat",
        "end repeat",
        "tell application \"Terminal\" to close window id w",
        "end try",
        "end run"
    ];

    /// <summary>
    ///     Closes the window whose tab runs on a tty once nothing runs in it any more (up to 10 s): an agent's run that ended
    ///     with 0 (<c>runner.end</c>), as Windows Terminal closes such a tab. A window closed already (a profile that closes
    ///     it) ends the script without a word; a run that failed keeps its window and its last output.
    /// </summary>
    private static readonly string[] CloseTtyWhenDone =
    [
        "on run argv",
        "set targetTty to item 1 of argv",
        "if application \"Terminal\" is not running then return",
        "repeat 40 times",
        "set found to false",
        "tell application \"Terminal\"",
        "repeat with w in windows",
        "repeat with t in tabs of w",
        "if tty of t is targetTty then",
        "set found to true",
        "set wid to id of w",
        "set n to count of (processes of t)",
        "end if",
        "end repeat",
        "end repeat",
        "end tell",
        "if not found then return",
        "if n is 0 then",
        "tell application \"Terminal\" to close window id wid",
        "return",
        "end if",
        "delay 0.25",
        "end repeat",
        "end run"
    ];

    public ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target, ServerRun? server = null)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var run = TerminalCommands.RunArguments(HostOs.MacOS, request, server);
        var command =
            $"{ClearScreen} && cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(run)}";
        return Osa(command);
    }

    public ProcessStartSpec ForProgram(string program, string folder)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, folder, nameof(folder));
        TerminalCommands.RequireFullPath(HostOs.MacOS, program, nameof(program));
        return Osa($"{ClearScreen} && cd {ShellQuote.Posix(folder)} && unset NVIM && exec {ShellQuote.Posix(program)}");
    }

    /// <summary>Terminal keeps the window itself (no closing script), so no CLI runs between: <paramref name="cliPath" /> is unused.</summary>
    public ProcessStartSpec ForSetupToken(string claudePath, string cliPath, string folder)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, folder, nameof(folder));
        if (claudePath != BareClaude) TerminalCommands.RequireFullPath(HostOs.MacOS, claudePath, nameof(claudePath));

        return Osa($"{ClearScreen} && cd {ShellQuote.Posix(folder)} && {ShellQuote.Posix(claudePath)} setup-token");
    }

    public ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var arguments = TerminalCommands.SwitchArguments(HostOs.MacOS, request);
        return Osa(
            $"{ClearScreen} && cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(arguments)}",
            ScriptClosingWhenDone);
    }

    public ProcessStartSpec ForInstall(InstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var arguments = TerminalCommands.InstallArguments(HostOs.MacOS, request);
        return Osa(
            $"{ClearScreen} && cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(arguments)}",
            ScriptClosingWhenDone);
    }

    public ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var arguments = TerminalCommands.UninstallArguments(HostOs.MacOS, request);
        return Osa(
            $"{ClearScreen} && cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(arguments)}",
            ScriptClosingWhenDone);
    }

    public ProcessStartSpec ForCommand(string program, IReadOnlyList<string> arguments, string folder, bool keepWindow)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, program, nameof(program));
        TerminalCommands.RequireFullPath(HostOs.MacOS, folder, nameof(folder));
        var command =
            $"{ClearScreen} && cd {ShellQuote.Posix(folder)} && exec {ShellQuote.Posix(program)} {ShellQuote.Join(arguments)}";
        return keepWindow ? Osa(command) : Osa(command, ScriptClosingWhenDone);
    }

    /// <summary>The window of the tab on <paramref name="tty" />, closed once its run has ended (<see cref="CloseTtyWhenDone" />).</summary>
    /// <exception cref="ArgumentException">Not a terminal device.</exception>
    public static ProcessStartSpec CloseWhenDone(string tty)
    {
        if (MacSessionFocus.ParseTty(tty) != tty || !tty.StartsWith("/dev/tty", StringComparison.Ordinal))
            throw new ArgumentException($"Not a Terminal device: {tty}", nameof(tty));

        return Osa(tty, CloseTtyWhenDone);
    }

    private static ProcessStartSpec Osa(string shellCommand, string[]? script = null)
    {
        var arguments = (script ?? Script).SelectMany(line => new[] { "-e", line }).Append(shellCommand).ToList();
        return new ProcessStartSpec(OsaScript, arguments, ProcessStartSpec.NoEnvironment, null);
    }
}