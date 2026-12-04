using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Services.Launch.Terminals;

/// <summary>
///     macOS Terminal.app through AppleScript. The shell command travels as an argument of the script's
///     run handler (no AppleScript quoting), and every value in it is single-quoted for the shell.
///     Terminal.app always opens a new window for <c>do script</c>.
/// </summary>
public sealed class MacTerminalCommands : ITerminalCommands
{
    public const string OsaScript = "/usr/bin/osascript";

    /// <summary>When claude is not found in the usual places the login shell's PATH resolves it.</summary>
    public const string BareClaude = "claude";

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
    ///     profile that closes it) ends the wait without a word. Agents and setup-token keep their windows: their last output
    ///     matters.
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

    public ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var run = TerminalCommands.RunArguments(HostOs.MacOS, request);
        var command =
            $"cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(run)}";
        return Osa(command);
    }

    public ProcessStartSpec ForSetupToken(string claudePath, string folder)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, folder, nameof(folder));
        if (claudePath != BareClaude) TerminalCommands.RequireFullPath(HostOs.MacOS, claudePath, nameof(claudePath));

        return Osa($"cd {ShellQuote.Posix(folder)} && {ShellQuote.Posix(claudePath)} setup-token");
    }

    public ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var arguments = TerminalCommands.SwitchArguments(HostOs.MacOS, request);
        return Osa(
            $"cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(arguments)}",
            ScriptClosingWhenDone);
    }

    public ProcessStartSpec ForInstall(InstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var arguments = TerminalCommands.InstallArguments(HostOs.MacOS, request);
        return Osa(
            $"cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(arguments)}",
            ScriptClosingWhenDone);
    }

    public ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.MacOS, cliPath, nameof(cliPath));
        var arguments = TerminalCommands.UninstallArguments(HostOs.MacOS, request);
        return Osa(
            $"cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(arguments)}",
            ScriptClosingWhenDone);
    }

    private static ProcessStartSpec Osa(string shellCommand, string[]? script = null)
    {
        var arguments = (script ?? Script).SelectMany(line => new[] { "-e", line }).Append(shellCommand).ToList();
        return new ProcessStartSpec(OsaScript, arguments, ProcessStartSpec.NoEnvironment, null);
    }
}