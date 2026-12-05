using AgentsTray.Sandbox.Agents.Agy;
using AgentsTray.Sandbox.Agents.Claude;
using AgentsTray.Sandbox.Agents.Codex;
using AgentsTray.Sandbox.Hub;
using AgentsTray.Sandbox.Tools.Terminal;
using AgentsTray.Sandbox.Tools.WinGet;

namespace AgentsTray.Sandbox;

/// <summary>
///     Plays the program its file is named after. The agents, as their downloads are named before and after their
///     installers run: <c>claude</c>, <c>claude-2.1.0-win32-x64</c>; <c>codex</c>, <c>codex-x86_64-pc-windows-msvc</c>;
///     <c>agy</c>, <c>antigravity</c>, <c>cli_windows_x64</c>. The tools the app drives around them: <c>wt</c>,
///     <c>winget</c>.
/// </summary>
public static class Program
{
    public const int UnknownRole = 64;

    public static async Task<int> Main(string[] args)
    {
        var name = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "").ToLowerInvariant();
        return RoleOf(name) switch
        {
            "claude" => await new ClaudeEmulator(args, HubClient.FromEnvironment()).RunAsync(),
            "codex" => await new CodexEmulator(args, HubClient.FromEnvironment()).RunAsync(),
            "agy" => await new AgyEmulator(args, HubClient.FromEnvironment()).RunAsync(),
            "wt" => await new WindowsTerminal(args, HubClient.FromEnvironment()).RunAsync(),
            "winget" => await new WinGetEmulator(args).RunAsync(),
            _ => Unknown(name)
        };
    }

    public static string? RoleOf(string name)
    {
        if (name is "wt" or "winget") return name;
        if (name.StartsWith("claude", StringComparison.Ordinal)) return "claude";
        if (name.StartsWith("codex", StringComparison.Ordinal)) return "codex";
        if (name.StartsWith("agy", StringComparison.Ordinal) || name.StartsWith("antigravity", StringComparison.Ordinal) ||
            name.StartsWith("cli_", StringComparison.Ordinal))
            return "agy";

        return null;
    }

    private static int Unknown(string name)
    {
        Console.Error.WriteLine(
            $"sandbox-emulator: no role for '{name}'; copy it as claude, codex, agy, wt or winget.");
        return UnknownRole;
    }
}
