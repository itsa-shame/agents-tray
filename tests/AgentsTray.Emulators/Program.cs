using AgentsTray.Emulators.Agy;
using AgentsTray.Emulators.Claude;
using AgentsTray.Emulators.Codex;
using AgentsTray.Emulators.Hub;
using AgentsTray.Emulators.Terminal;

namespace AgentsTray.Emulators;

/// <summary>
///     Plays the program its file is named after, as the real downloads are named before and after their installers
///     run: <c>claude</c>, <c>claude-2.1.0-win32-x64</c>; <c>codex</c>; <c>agy</c>, <c>antigravity</c>,
///     <c>cli_windows_x64</c>; <c>wt</c>.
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
            _ => Unknown(name)
        };
    }

    public static string? RoleOf(string name)
    {
        if (name == "wt") return "wt";
        if (name.StartsWith("claude", StringComparison.Ordinal)) return "claude";
        if (name.StartsWith("codex", StringComparison.Ordinal)) return "codex";
        if (name.StartsWith("agy", StringComparison.Ordinal) || name.StartsWith("antigravity", StringComparison.Ordinal) ||
            name.StartsWith("cli_", StringComparison.Ordinal))
            return "agy";

        return null;
    }

    private static int Unknown(string name)
    {
        Console.Error.WriteLine($"agent-emulator: no role for '{name}'; copy it as claude, codex, agy or wt.");
        return UnknownRole;
    }
}
