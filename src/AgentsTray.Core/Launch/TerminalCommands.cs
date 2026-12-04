using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;
using AgentsTray.Domain;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Launch;

/// <summary>How a new agent (or <c>claude setup-token</c>) gets a terminal of its own on this OS.</summary>
public interface ITerminalCommands
{
    /// <summary>A terminal running <c>agents-tray-cli run</c> in the request's folder.</summary>
    ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target);

    /// <summary>A terminal running <c>claude setup-token</c> in <paramref name="folder" />.</summary>
    ProcessStartSpec ForSetupToken(string claudePath, string folder);

    /// <summary>A terminal running <c>agents-tray-cli switch</c>: one install of an agent moved to another version.</summary>
    ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath);

    /// <summary>A terminal running <c>agents-tray-cli install</c>: an agent installed with one of its documented methods.</summary>
    ProcessStartSpec ForInstall(InstallRequest request, string cliPath);

    /// <summary>A terminal running <c>agents-tray-cli uninstall</c>: one install of an agent removed.</summary>
    ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath);
}

/// <summary>Remove the install at <paramref name="Install" />; the terminal starts in <paramref name="Folder" />.</summary>
public sealed record UninstallRequest(AgentKind Agent, string Install, string Folder);

/// <summary>
///     Move the install at <paramref name="Install" /> to <paramref name="Version" />; the terminal starts in
///     <paramref name="Folder" />.
/// </summary>
public sealed record SwitchRequest(AgentKind Agent, string Install, string Version, string Folder);

/// <summary>
///     Install <paramref name="Agent" /> with <paramref name="Method" />; the terminal starts in
///     <paramref name="Folder" />.
/// </summary>
public sealed record InstallRequest(AgentKind Agent, InstallMethod Method, string Folder);

public static class TerminalCommands
{
    /// <param name="linuxTerminal">The terminal emulator on Linux (see <see cref="LinuxTerminals.Resolve" />).</param>
    public static ITerminalCommands For(HostOs os, string? linuxTerminal = null)
    {
        return os switch
        {
            HostOs.Windows => new WindowsTerminalCommands(),
            HostOs.MacOS => new MacTerminalCommands(),
            _ => new LinuxTerminalCommands(linuxTerminal ?? LinuxTerminals.Fallback)
        };
    }

    /// <summary>
    ///     The CLI arguments that start an agent, after the CLI path: Claude's subscription, or the agent and a
    ///     subscription besides its main one.
    /// </summary>
    internal static List<string> RunArguments(HostOs os, LaunchRequest request)
    {
        Validate(os, request);
        List<string> arguments = request.Agent == AgentKind.Claude
            ? ["run", "--account", request.AccountId]
            : ["run", "--agent", AgentKinds.Code(request.Agent)];
        if (request.Agent != AgentKind.Claude && !IsMainAccount(request.Agent, request.AccountId))
            arguments.AddRange(["--account", request.AccountId]);

        if (request.ResumeSessionId is not null) arguments.AddRange(["--resume", request.ResumeSessionId]);

        if (request.SignIn)
            arguments.Add("--sign-in");
        else if (request.ConfigId is { } config) arguments.AddRange(["--config", config]);

        return arguments;
    }

    /// <summary>The CLI arguments of a switch, after the CLI path; the paths and the version are checked first.</summary>
    internal static List<string> SwitchArguments(HostOs os, SwitchRequest request)
    {
        RequireFullPath(os, request.Install, nameof(request));
        RequireFullPath(os, request.Folder, nameof(request));
        var version = SemanticVersion.Parse(request.Version)?.ToString()
                      ?? throw new ArgumentException($"Not a version: {request.Version}", nameof(request));
        return ["switch", "--agent", AgentKinds.Code(request.Agent), "--install", request.Install, "--to", version];
    }

    internal static List<string> InstallArguments(HostOs os, InstallRequest request)
    {
        RequireFullPath(os, request.Folder, nameof(request));
        return ["install", "--agent", AgentKinds.Code(request.Agent), "--method", InstallPlans.Code(request.Method)];
    }

    internal static List<string> UninstallArguments(HostOs os, UninstallRequest request)
    {
        RequireFullPath(os, request.Install, nameof(request));
        RequireFullPath(os, request.Folder, nameof(request));
        return ["uninstall", "--agent", AgentKinds.Code(request.Agent), "--install", request.Install];
    }

    /// <summary>
    ///     The agent's own login and folder: its main subscription (Claude's main id counts too, as older callers passed
    ///     it).
    /// </summary>
    public static bool IsMainAccount(AgentKind agent, string accountId)
    {
        return accountId == AccountsState.MainIdOf(agent) || accountId == AccountsState.MainId;
    }

    internal static void Validate(HostOs os, LaunchRequest request)
    {
        if (!Host.IsFullPath(os, request.Folder))
            throw new ArgumentException($"Not a full path: {request.Folder}", nameof(request));

        if (!Ids.IsAccountId(request.AccountId))
            throw new ArgumentException("The account id is not valid.", nameof(request));

        if (request.ResumeSessionId is not null && !Ids.IsSessionId(request.ResumeSessionId))
            throw new ArgumentException("The session id is not valid.", nameof(request));

        if (request.ConfigId is not null && !LaunchConfigs.IsId(request.ConfigId))
            throw new ArgumentException("The configuration id is not valid.", nameof(request));

        if (request.SignIn && (request.Agent == AgentKind.Claude || request.ResumeSessionId is not null))
            throw new ArgumentException("Only Codex and Antigravity sign in from the tray, and not while resuming.",
                nameof(request));
    }

    internal static void RequireFullPath(HostOs os, string path, string parameter)
    {
        if (!Host.IsFullPath(os, path)) throw new ArgumentException($"Not a full path: {path}", parameter);
    }
}

/// <summary>Windows Terminal: <c>wt.exe -w new new-tab -d &lt;folder&gt; &lt;cli&gt; run …</c>.</summary>
public sealed class WindowsTerminalCommands : ITerminalCommands
{
    public const string Terminal = "wt.exe";

    // wt.exe splits its command line into commands at ';' and has its own quoting.
    private static readonly char[] UnsafeChars = [';', '"'];

    public ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target)
    {
        RequireSafePath(request.Folder, nameof(request));
        RequireSafePath(cliPath, nameof(cliPath));
        List<string> arguments =
        [
            .. WindowArguments(target), "new-tab", "-d", request.Folder, cliPath,
            .. TerminalCommands.RunArguments(HostOs.Windows, request)
        ];
        return new ProcessStartSpec(Terminal, arguments, ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForSetupToken(string claudePath, string folder)
    {
        RequireSafePath(claudePath, nameof(claudePath));
        RequireSafePath(folder, nameof(folder));
        return new ProcessStartSpec(
            Terminal,
            [.. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", folder, claudePath, "setup-token"],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath)
    {
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(request.Install, nameof(request));
        RequireSafePath(request.Folder, nameof(request));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", request.Folder, cliPath,
                .. TerminalCommands.SwitchArguments(HostOs.Windows, request)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForInstall(InstallRequest request, string cliPath)
    {
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(request.Folder, nameof(request));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", request.Folder, cliPath,
                .. TerminalCommands.InstallArguments(HostOs.Windows, request)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    public ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath)
    {
        RequireSafePath(cliPath, nameof(cliPath));
        RequireSafePath(request.Install, nameof(request));
        RequireSafePath(request.Folder, nameof(request));
        return new ProcessStartSpec(
            Terminal,
            [
                .. WindowArguments(TerminalTarget.NewWindow), "new-tab", "-d", request.Folder, cliPath,
                .. TerminalCommands.UninstallArguments(HostOs.Windows, request)
            ],
            ProcessStartSpec.NoEnvironment, null);
    }

    private static string[] WindowArguments(TerminalTarget target)
    {
        return target == TerminalTarget.NewTab ? ["-w", "0"] : ["-w", "new"];
    }

    private static void RequireSafePath(string path, string parameter)
    {
        if (!Host.IsFullPath(HostOs.Windows, path) || path.IndexOfAny(UnsafeChars) >= 0)
            throw new ArgumentException($"Not a full path Windows Terminal can take: {path}", parameter);
    }
}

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

/// <summary>
///     A Linux terminal emulator running the CLI directly (no shell in between): <c>run --cwd</c> sets
///     the folder, so the only differences between terminals are how they take a command.
/// </summary>
public sealed class LinuxTerminalCommands(string terminal) : ITerminalCommands
{
    public string Terminal { get; } = terminal;

    public ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        var run = TerminalCommands.RunArguments(HostOs.Linux, request);
        run.InsertRange(1, ["--cwd", request.Folder]);
        return new ProcessStartSpec(Terminal, [.. LinuxTerminals.CommandPrefix(Terminal), cliPath, .. run],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }

    public ProcessStartSpec ForSetupToken(string claudePath, string folder)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, claudePath, nameof(claudePath));
        TerminalCommands.RequireFullPath(HostOs.Linux, folder, nameof(folder));
        return new ProcessStartSpec(Terminal, [.. LinuxTerminals.CommandPrefix(Terminal), claudePath, "setup-token"],
            ProcessStartSpec.NoEnvironment, folder);
    }

    public ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.SwitchArguments(HostOs.Linux, request)
            ],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }

    public ProcessStartSpec ForInstall(InstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.InstallArguments(HostOs.Linux, request)
            ],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }

    public ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath)
    {
        TerminalCommands.RequireFullPath(HostOs.Linux, cliPath, nameof(cliPath));
        return new ProcessStartSpec(Terminal,
            [
                .. LinuxTerminals.CommandPrefix(Terminal), cliPath,
                .. TerminalCommands.UninstallArguments(HostOs.Linux, request)
            ],
            ProcessStartSpec.NoEnvironment, request.Folder);
    }
}

/// <summary>Which terminal emulator to use on Linux and how it takes a command line.</summary>
public static class LinuxTerminals
{
    public const string Fallback = "xterm";

    /// <summary>xdg-terminal-exec (the freedesktop default-terminal launcher) first, then $TERMINAL, then common ones.</summary>
    public static readonly IReadOnlyList<string> Preferred =
    [
        "xdg-terminal-exec", "alacritty", "kitty", "ghostty", "foot", "wezterm", "ptyxis", "gnome-terminal", "kgx",
        "konsole",
        "xfce4-terminal", "tilix", "xterm"
    ];

    /// <param name="configured">The terminal set in the settings (Launch → Terminal), if any.</param>
    /// <param name="terminalVariable">$TERMINAL.</param>
    /// <param name="isOnPath">Tells whether a program name resolves on PATH.</param>
    public static string Resolve(string? configured, string? terminalVariable, Func<string, bool> isOnPath)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return configured.Trim();

        if (isOnPath(Preferred[0])) return Preferred[0];

        if (!string.IsNullOrWhiteSpace(terminalVariable) && isOnPath(terminalVariable.Trim()))
            return terminalVariable.Trim();

        return Preferred.Skip(1).FirstOrDefault(isOnPath) ?? Fallback;
    }

    /// <summary>The arguments that come before the command: "--" for GNOME-style terminals, "-e" for the classic ones.</summary>
    public static IReadOnlyList<string> CommandPrefix(string terminal)
    {
        return Path.GetFileName(terminal) switch
        {
            "xdg-terminal-exec" or "kitty" or "foot" => [],
            "gnome-terminal" or "kgx" or "ptyxis" or "tilix" => ["--"],
            "wezterm" => ["start", "--"],
            "xfce4-terminal" => ["-x"],
            _ => ["-e"]
        };
    }

    public static bool IsOnPath(string program, string? pathVariable)
    {
        if (program.StartsWith('/')) return File.Exists(program);

        return (pathVariable ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Any(directory => File.Exists(Path.Combine(directory, program)));
    }
}

/// <summary>Opens a folder in the platform's file manager.</summary>
public static class FolderCommand
{
    public static ProcessStartSpec For(HostOs os, string folder)
    {
        return os switch
        {
            HostOs.Windows => ProcessStartSpec.Of("explorer.exe", folder),
            HostOs.MacOS => ProcessStartSpec.Of("/usr/bin/open", folder),
            _ => ProcessStartSpec.Of("xdg-open", folder)
        };
    }
}