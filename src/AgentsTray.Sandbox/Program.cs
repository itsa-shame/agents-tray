using AgentsTray.Sandbox.Agents.Agy;
using AgentsTray.Sandbox.Agents.Claude;
using AgentsTray.Sandbox.Agents.Codex;
using AgentsTray.Sandbox.Hub;
using AgentsTray.Sandbox.Tools.Keys;
using AgentsTray.Sandbox.Tools.Terminal;
using AgentsTray.Sandbox.Tools.WinGet;

namespace AgentsTray.Sandbox;

/// <summary>
///     Plays the program its file is named after. The agents, as their downloads are named before and after their
///     installers run: <c>claude</c>, <c>claude-2.1.0-win32-x64</c>; <c>codex</c>, <c>codex-x86_64-pc-windows-msvc</c>;
///     <c>agy</c>, <c>antigravity</c>, <c>cli_windows_x64</c>. The tools the app drives around them: the terminals
///     (<c>wt</c> on Windows, <c>xdg-terminal-exec</c> on Linux, <c>osascript</c> for Terminal.app on macOS),
///     <c>winget</c>, and the key stores (<c>security</c> on macOS, <c>secret-tool</c> on Linux).
/// </summary>
public static class Program
{
    public const int UnknownRole = 64;

    public static async Task<int> Main(string[] args)
    {
        var path = Environment.ProcessPath ?? "";
        var name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        return RoleOfPath(path) switch
        {
            "claude" => await new ClaudeEmulator(args, HubClient.FromEnvironment()).RunAsync(),
            "codex" => await new CodexEmulator(args, HubClient.FromEnvironment()).RunAsync(),
            "agy" => await new AgyEmulator(args, HubClient.FromEnvironment()).RunAsync(),
            "wt" => await new WindowsTerminal(args, HubClient.FromEnvironment()).RunAsync(),
            "winget" => await new WinGetEmulator(args).RunAsync(),
            LinuxTerminal.Name => await new LinuxTerminal(args, HubClient.FromEnvironment()).RunAsync(),
            MacTerminal.Name => await new MacTerminal(args, HubClient.FromEnvironment()).RunAsync(),
            "security" => RunKeyTool(ring => new SecurityTool(args, ring, Console.In).Run()),
            "secret-tool" => RunKeyTool(ring => new SecretTool(args, ring, Console.In).Run()),
            _ => Unknown(name)
        };
    }

    /// <summary>
    ///     The role of the file this process runs from: by its name, else by where it is kept — Claude's builds are
    ///     <c>~/.local/share/claude/versions/&lt;version&gt;</c>, which the launcher links to on macOS and Linux (the process
    ///     path is the link's target there).
    /// </summary>
    public static string? RoleOfPath(string path)
    {
        if (RoleOf(Path.GetFileNameWithoutExtension(path).ToLowerInvariant()) is { } role) return role;

        var folder = Path.GetDirectoryName(path);
        return Path.GetFileName(folder) == "versions" && Path.GetFileName(Path.GetDirectoryName(folder)) == "claude"
            ? "claude"
            : null;
    }

    public static string? RoleOf(string name)
    {
        if (name is "wt" or "winget" or LinuxTerminal.Name or MacTerminal.Name or "security" or "secret-tool") return name;
        if (name.StartsWith("claude", StringComparison.Ordinal)) return "claude";
        if (name.StartsWith("codex", StringComparison.Ordinal)) return "codex";
        if (name.StartsWith("agy", StringComparison.Ordinal) || name.StartsWith("antigravity", StringComparison.Ordinal) ||
            name.StartsWith("cli_", StringComparison.Ordinal))
            return "agy";

        return null;
    }

    private static int RunKeyTool(Func<KeyRing, int> run)
    {
        return SandboxHome.MachineFile(KeyRing.FileName) is { } file ? run(new KeyRing(file)) : SandboxHome.OutsideSandbox;
    }

    private static int Unknown(string name)
    {
        Console.Error.WriteLine(
            $"sandbox-emulator: no role for '{name}'; copy it as claude, codex, agy, wt, xdg-terminal-exec, osascript, winget, security or secret-tool.");
        return UnknownRole;
    }
}
