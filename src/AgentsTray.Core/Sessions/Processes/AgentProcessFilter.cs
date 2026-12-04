using AgentsTray.Domain;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Sessions.Processes;

/// <summary>
///     Tells an interactive agent session (the TUI) from the other processes the same executable runs
///     as: Codex's app-server, exec, login, MCP server…; Antigravity's background updater, IDE hub,
///     ACP server, remote-control daemon, print mode…
/// </summary>
public static class AgentProcessFilter
{
    private static readonly HashSet<string> CodexBackground = new(StringComparer.Ordinal)
    {
        "exec", "e", "review", "login", "logout", "mcp", "mcp-server", "app-server", "app", "completion", "sandbox",
        "debug",
        "apply", "a", "cloud", "cloud-tasks", "features", "help", "responses-api-proxy", "stdio-to-uds", "generate-ts",
        "generate-json-schema", "update", "doctor", "plugin", "hooks", "archive"
    };

    private static readonly HashSet<string> CodexValueFlags = new(StringComparer.Ordinal)
    {
        "-m", "--model", "-c", "--config", "-C", "--cd", "-p", "--profile", "-s", "--sandbox", "-a",
        "--ask-for-approval",
        "-i", "--image", "--local-provider", "--add-dir", "--enable", "--disable"
    };

    private static readonly HashSet<string> AgyBackground = new(StringComparer.Ordinal)
    {
        "acp", "remote-control", "install", "uninstall", "login", "logout", "plugin", "update", "mcp", "completion",
        "help",
        "version", "doctor"
    };

    private static readonly HashSet<string> AgyBackgroundFlags = new(StringComparer.Ordinal)
    {
        "--bg-updater", "--hub", "-p", "--print", "--prompt", "--version", "-v", "--help", "-h"
    };

    private static readonly HashSet<string> AgyValueFlags = new(StringComparer.Ordinal)
    {
        "--conversation", "-m", "--model", "--log-file", "--output-format", "--app_data_dir", "--app-data-dir",
        "--gemini_dir", "--gemini-dir", "--hub-port"
    };

    /// <summary>The process names an agent's sessions run under (without .exe).</summary>
    public static IReadOnlyList<string> ProcessNames(AgentKind kind)
    {
        return kind switch
        {
            AgentKind.Codex => ["codex"],
            // Homebrew's cask runs the real binary as "antigravity" behind an "agy" wrapper.
            AgentKind.Antigravity => ["agy", "antigravity"],
            _ => ["claude"]
        };
    }

    /// <summary>Whether the arguments start an interactive session; unknown arguments (null) count as one.</summary>
    public static bool IsInteractive(AgentKind kind, IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return true;

        return kind switch
        {
            AgentKind.Codex => !arguments.Any(IsVersionOrHelp)
                               && (FirstPositional(arguments, CodexValueFlags) is not { } command ||
                                   !CodexBackground.Contains(command)),
            AgentKind.Antigravity => !arguments.Any(argument => AgyBackgroundFlags.Contains(FlagName(argument)))
                                     && (FirstPositional(arguments, AgyValueFlags) is not { } subcommand ||
                                         !AgyBackground.Contains(subcommand)),
            _ => true
        };
    }

    /// <summary>
    ///     The session a Codex TUI was asked to resume (<c>codex resume &lt;id&gt;</c>), if the id is on its command
    ///     line.
    /// </summary>
    public static string? ResumedSessionId(AgentKind kind, IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return null;

        if (kind == AgentKind.Antigravity)
        {
            var index = arguments.ToList().FindIndex(argument => argument == "--conversation");
            if (index >= 0 && index + 1 < arguments.Count && Ids.IsSessionId(arguments[index + 1]))
                return arguments[index + 1];

            return arguments
                .Where(argument => argument.StartsWith("--conversation=", StringComparison.Ordinal))
                .Select(argument => argument["--conversation=".Length..])
                .FirstOrDefault(Ids.IsSessionId);
        }

        if (kind != AgentKind.Codex) return null;

        var positionals = Positionals(arguments, CodexValueFlags).ToList();
        return positionals is ["resume", var id, ..] && Ids.IsSessionId(id) && id.Length >= 32 ? id : null;
    }

    /// <summary>
    ///     The folder an <c>agy</c> runs on (<c>--gemini_dir</c>, also <c>-gemini_dir</c> and the value as the next
    ///     argument, as Go's flag package takes it); null for its own folder (~/.gemini).
    /// </summary>
    public static string? AgyGeminiDir(IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return null;

        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            var name = FlagName(argument).TrimStart('-');
            if (!argument.StartsWith('-') || name != "gemini_dir") continue;

            var value = argument.Contains('=') ? argument[(argument.IndexOf('=') + 1)..] :
                i + 1 < arguments.Count ? arguments[i + 1] : null;
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        return null;
    }

    private static bool IsVersionOrHelp(string argument)
    {
        return argument is "--version" or "-V" or "--help" or "-h";
    }

    private static string FlagName(string argument)
    {
        var equals = argument.IndexOf('=');
        return equals > 0 ? argument[..equals] : argument;
    }

    private static string? FirstPositional(IReadOnlyList<string> arguments, HashSet<string> valueFlags)
    {
        return Positionals(arguments, valueFlags).FirstOrDefault();
    }

    private static IEnumerable<string> Positionals(IReadOnlyList<string> arguments, HashSet<string> valueFlags)
    {
        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (argument == "--")
            {
                foreach (var rest in arguments.Skip(i + 1)) yield return rest;

                yield break;
            }

            if (argument.StartsWith('-'))
            {
                if (valueFlags.Contains(argument)) i++;

                continue;
            }

            yield return argument;
        }
    }
}