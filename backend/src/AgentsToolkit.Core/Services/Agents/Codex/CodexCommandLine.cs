using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Domain;

namespace AgentsToolkit.Core.Services.Agents.Codex;

/// <summary>
///     A codex process's command line: an interactive session (the TUI) told from the other processes the same executable
///     runs as (its app-server, exec, login, MCP server…), and the session a TUI was asked to resume.
/// </summary>
public static class CodexCommandLine
{
    /// <summary>The process name its sessions run under (without .exe).</summary>
    public static readonly IReadOnlyList<string> ProcessNames = ["codex"];

    private static readonly HashSet<string> Background = new(StringComparer.Ordinal)
    {
        "exec", "e", "review", "login", "logout", "mcp", "mcp-server", "app-server", "app", "completion", "sandbox",
        "debug",
        "apply", "a", "cloud", "cloud-tasks", "features", "help", "responses-api-proxy", "stdio-to-uds", "generate-ts",
        "generate-json-schema", "update", "doctor", "plugin", "hooks", "archive"
    };

    private static readonly HashSet<string> ValueFlags = new(StringComparer.Ordinal)
    {
        "-m", "--model", "-c", "--config", "-C", "--cd", "-p", "--profile", "-s", "--sandbox", "-a",
        "--ask-for-approval",
        "-i", "--image", "--local-provider", "--add-dir", "--enable", "--disable"
    };

    /// <summary>Whether the arguments start an interactive session; unknown arguments (null) count as one.</summary>
    public static bool IsInteractive(IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return true;

        return !arguments.Any(IsVersionOrHelp)
               && (CommandLineArgs.FirstPositional(arguments, ValueFlags) is not { } command ||
                   !Background.Contains(command));
    }

    /// <summary>The session a TUI was asked to resume (<c>codex resume &lt;id&gt;</c>), if the id is on its command line.</summary>
    public static string? ResumedSessionId(IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return null;

        var positionals = CommandLineArgs.Positionals(arguments, ValueFlags).ToList();
        return positionals is ["resume", var id, ..] && Ids.IsSessionId(id) && id.Length >= 32 ? id : null;
    }

    private static bool IsVersionOrHelp(string argument)
    {
        return argument is "--version" or "-V" or "--help" or "-h";
    }
}