using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Terminals;

/// <summary>
///     An agent in a terminal other than the system's one (<see cref="ITerminalCommands" /> keeps those): the CLI's
///     <c>run</c> as the terminal's command. Windows terminals run the CLI directly; macOS ones start it through the
///     user's login shell, as Terminal does, so the agent sees the user's PATH; Linux ones take it as
///     <see cref="LinuxTerminalCommands" /> does.
/// </summary>
public static class AppTerminals
{
    /// <summary>The terminals this class starts, per OS (the system's ones and Linux's emulators aside).</summary>
    public static bool Handles(HostOs os, string appId)
    {
        return os switch
        {
            HostOs.Windows => appId is LaunchAppIds.Console or LaunchAppIds.WezTerm or LaunchAppIds.Alacritty,
            HostOs.MacOS => appId is LaunchAppIds.Iterm2 or LaunchAppIds.Ghostty or LaunchAppIds.WezTerm
                or LaunchAppIds.Kitty or LaunchAppIds.Alacritty,
            _ => false
        };
    }

    /// <param name="app">The terminal as the scan found it (its program, or its bundle on macOS).</param>
    /// <param name="loginShell">macOS: the user's shell ($SHELL).</param>
    /// <exception cref="ArgumentException">A path that is not a full one, or a terminal this class does not start.</exception>
    public static ProcessStartSpec ForAgent(HostOs os, LaunchApp app, LaunchRequest request, string cliPath,
        string loginShell, ServerRun? server = null)
    {
        TerminalCommands.RequireFullPath(os, cliPath, nameof(cliPath));
        TerminalCommands.RequireFullPath(os, app.Path, nameof(app));
        var run = TerminalCommands.RunArguments(os, request, server);
        run.InsertRange(1, ["--cwd", request.Folder]);
        return os switch
        {
            HostOs.Windows => Windows(app, request.Folder, [cliPath, .. run]),
            HostOs.MacOS => Mac(app, request.Folder,
                $"{MacTerminalCommands.ClearScreen} && cd {ShellQuote.Posix(request.Folder)} && exec {ShellQuote.Posix(cliPath)} {ShellQuote.Join(run)}",
                loginShell),
            _ => throw new ArgumentException($"Not a terminal of this OS: {app.Id}", nameof(app))
        };
    }

    /// <summary>
    ///     A program in the terminal, in <paramref name="folder" />: a server's sign-in or CLI command through
    ///     <c>ssh -t</c>. The terminal keeps or closes its window as it does for any program.
    /// </summary>
    /// <exception cref="ArgumentException">A path that is not a full one, or a terminal this class does not start.</exception>
    public static ProcessStartSpec ForCommand(HostOs os, LaunchApp app, string program, IReadOnlyList<string> arguments,
        string folder, string loginShell)
    {
        TerminalCommands.RequireFullPath(os, program, nameof(program));
        TerminalCommands.RequireFullPath(os, app.Path, nameof(app));
        return os switch
        {
            HostOs.Windows => Windows(app, folder, [program, .. arguments]),
            HostOs.MacOS => Mac(app, folder,
                $"{MacTerminalCommands.ClearScreen} && cd {ShellQuote.Posix(folder)} && exec {ShellQuote.Posix(program)} {ShellQuote.Join(arguments)}",
                loginShell),
            _ => throw new ArgumentException($"Not a terminal of this OS: {app.Id}", nameof(app))
        };
    }

    private static ProcessStartSpec Windows(LaunchApp app, string folder, List<string> command)
    {
        List<string> arguments = app.Id switch
        {
            // conhost takes what follows "--" as its client's command line: a classic console window, whatever the
            // default terminal application is.
            LaunchAppIds.Console => ["--", .. command],
            LaunchAppIds.WezTerm => ["start", "--cwd", folder, "--", .. command],
            LaunchAppIds.Alacritty => ["--working-directory", folder, "-e", .. command],
            _ => throw new ArgumentException($"Not a Windows terminal: {app.Id}", nameof(app))
        };
        return new ProcessStartSpec(app.Path, arguments, ProcessStartSpec.NoEnvironment, folder);
    }

    private static ProcessStartSpec Mac(LaunchApp app, string folder, string shellCommand, string loginShell)
    {
        if (app.Id == LaunchAppIds.Iterm2) return Iterm2(shellCommand);

        List<string> shell = [loginShell, "-l", "-c", shellCommand];
        return app.Id switch
        {
            // A running Ghostty ignores the arguments of another `open`: -n starts an instance of its own.
            LaunchAppIds.Ghostty => new ProcessStartSpec(MacTerminalCommands.Open,
                ["-na", app.Path, "--args", $"--working-directory={folder}", "-e", .. shell],
                ProcessStartSpec.NoEnvironment, folder),
            LaunchAppIds.WezTerm => new ProcessStartSpec(TerminalApps.MacExecutable(app.Path, "wezterm"),
                ["start", "--cwd", folder, "--", .. shell], ProcessStartSpec.NoEnvironment, folder),
            LaunchAppIds.Kitty => new ProcessStartSpec(TerminalApps.MacExecutable(app.Path, "kitty"),
                ["--single-instance", "--directory", folder, .. shell], ProcessStartSpec.NoEnvironment, folder),
            LaunchAppIds.Alacritty => new ProcessStartSpec(TerminalApps.MacExecutable(app.Path, "alacritty"),
                ["--working-directory", folder, "-e", .. shell], ProcessStartSpec.NoEnvironment, folder),
            _ => throw new ArgumentException($"Not a macOS terminal: {app.Id}", nameof(app))
        };
    }

    /// <summary>iTerm2 through AppleScript: a new window of the default profile, the command typed into its shell.</summary>
    private static ProcessStartSpec Iterm2(string shellCommand)
    {
        string[] script =
        [
            "on run argv",
            "tell application \"iTerm\"",
            "activate",
            "set w to (create window with default profile)",
            "tell current session of w to write text (item 1 of argv)",
            "end tell",
            "end run"
        ];
        var arguments = script.SelectMany(line => new[] { "-e", line }).Append(shellCommand).ToList();
        return new ProcessStartSpec(MacTerminalCommands.OsaScript, arguments, ProcessStartSpec.NoEnvironment, null);
    }
}
