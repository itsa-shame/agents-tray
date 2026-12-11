using AgentsTray.Domain.Agents;
using AgentsTray.Sandbox.Emulators.Agents;
using AgentsTray.Sandbox.Emulators.Tools;
using AgentsTray.Sandbox.Storage;
using AgentsTray.Sandbox.Storage.Keys;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Sandbox.Emulators;

/// <summary>
///     The programs the emulator plays, each by the name of the file it is copied as. The agents, as their downloads are
///     named before and after their installers run: <c>claude</c>, <c>claude-2.1.0-win32-x64</c>; <c>codex</c>,
///     <c>codex-x86_64-pc-windows-msvc</c>; <c>agy</c>, <c>antigravity</c>, <c>cli_windows_x64</c>. The tools the app
///     drives around them: the terminals (<c>wt</c> on Windows, <c>xdg-terminal-exec</c> on Linux, <c>osascript</c> for
///     Terminal.app on macOS), <c>winget</c>, and the key stores (<c>security</c> on macOS, <c>secret-tool</c> on Linux).
///     For remote agents (docs/testing/harness/remote.md): <c>ssh</c> and <c>ssh-keygen</c> reaching the sandbox's fake
///     servers, <c>tmux</c> on a fake server, <c>mutagen</c> keeping a folder and its copy in step.
/// </summary>
public static class EmulatorRoles
{
    public static EmulatorRole Claude { get; } = Agent(AgentKind.Claude, ["claude"], context => new ClaudeEmulator(context));

    public static IReadOnlyList<EmulatorRole> All { get; } =
    [
        Claude,
        Agent(AgentKind.Codex, ["codex"], context => new CodexEmulator(context)),
        Agent(AgentKind.Antigravity, ["agy", "antigravity", "cli_"], context => new AgyEmulator(context)),
        Tool(WindowsTerminal.Name, context => new WindowsTerminal(context)),
        Tool(LinuxTerminal.Name, context => new LinuxTerminal(context)),
        Tool(MacTerminal.Name, context => new MacTerminal(context)),
        Tool(WinGetEmulator.Name, context => new WinGetEmulator(context)),
        Tool(SecurityTool.Name, context =>
            new SecurityTool(context.Args, RingOf(context), context.Input, context.Logs.CreateLogger<SecurityTool>())),
        Tool(SecretTool.Name, context =>
            new SecretTool(context.Args, RingOf(context), context.Input, context.Logs.CreateLogger<SecretTool>())),
        Tool(SshEmulator.Name, context => new SshEmulator(context)),
        Tool(SshKeygenEmulator.Name, context => new SshKeygenEmulator(context)),
        Tool(TmuxEmulator.Name, context => new TmuxEmulator(context)),
        Tool(MutagenEmulator.Name, context => new MutagenEmulator(context))
    ];

    /// <summary>The names to copy the executable as, for the message of a file that plays nothing.</summary>
    public static string Names => string.Join(", ", All.SkipLast(1).Select(role => role.Name)) + " or " + All[^1].Name;

    /// <summary>
    ///     The role of the file this process runs from: by its name, else by where it is kept — Claude's builds are
    ///     <c>~/.local/share/claude/versions/&lt;version&gt;</c>, which the launcher links to on macOS and Linux (the process
    ///     path is the link's target there).
    /// </summary>
    public static EmulatorRole? OfPath(string path)
    {
        if (Of(Path.GetFileNameWithoutExtension(path).ToLowerInvariant()) is { } role) return role;

        var folder = Path.GetDirectoryName(path);
        return Path.GetFileName(folder) == "versions" && Path.GetFileName(Path.GetDirectoryName(folder)) == "claude"
            ? Claude
            : null;
    }

    /// <summary>The role a file name (lower case, no extension) plays; null for none.</summary>
    public static EmulatorRole? Of(string fileName)
    {
        return All.FirstOrDefault(role => role.PlaysFile(fileName));
    }

    private static EmulatorRole Agent(AgentKind kind, string[] prefixes, Func<EmulatorContext, IEmulator> create)
    {
        return new EmulatorRole(AgentKinds.CommandName(kind),
            name => prefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)), create);
    }

    private static EmulatorRole Tool(string name, Func<EmulatorContext, IEmulator> create)
    {
        return new EmulatorRole(name, fileName => fileName == name, create);
    }

    /// <summary>The sandbox machine's key store; null (the reason on stderr) outside a sandbox.</summary>
    private static KeyRing? RingOf(EmulatorContext context)
    {
        var logger = context.Logs.CreateLogger(typeof(EmulatorRoles));
        return SandboxHome.MachineFile(KeyRing.FileName, logger) is { } file ? new KeyRing(file) : null;
    }
}
