using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Domain;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     An agy process's command line: an interactive session told from the other processes the same executable runs as
///     (its background updater, IDE hub, ACP server, remote-control daemon, print mode…), the conversation it resumes, and
///     the folder it runs on.
/// </summary>
public static class AgyCommandLine
{
    /// <summary>
    ///     The process names its sessions run under (without .exe): Homebrew's cask runs the real binary as "antigravity"
    ///     behind an "agy" wrapper.
    /// </summary>
    public static readonly IReadOnlyList<string> ProcessNames = ["agy", "antigravity"];

    private static readonly HashSet<string> Background = new(StringComparer.Ordinal)
    {
        "acp", "remote-control", "install", "uninstall", "login", "logout", "plugin", "update", "mcp", "completion",
        "help",
        "version", "doctor"
    };

    private static readonly HashSet<string> BackgroundFlags = new(StringComparer.Ordinal)
    {
        "--bg-updater", "--hub", "-p", "--print", "--prompt", "--version", "-v", "--help", "-h"
    };

    private static readonly HashSet<string> ValueFlags = new(StringComparer.Ordinal)
    {
        "--conversation", "-m", "--model", "--log-file", "--output-format", "--app_data_dir", "--app-data-dir",
        "--gemini_dir", "--gemini-dir", "--hub-port"
    };

    /// <summary>Whether the arguments start an interactive session; unknown arguments (null) count as one.</summary>
    public static bool IsInteractive(IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return true;

        return !arguments.Any(argument => BackgroundFlags.Contains(CommandLineArgs.FlagName(argument)))
               && (CommandLineArgs.FirstPositional(arguments, ValueFlags) is not { } subcommand ||
                   !Background.Contains(subcommand));
    }

    /// <summary>The conversation it resumes (<c>--conversation &lt;id&gt;</c>), if the id is on its command line.</summary>
    public static string? ResumedSessionId(IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return null;

        var index = arguments.ToList().FindIndex(argument => argument == "--conversation");
        if (index >= 0 && index + 1 < arguments.Count && Ids.IsSessionId(arguments[index + 1]))
            return arguments[index + 1];

        return arguments
            .Where(argument => argument.StartsWith("--conversation=", StringComparison.Ordinal))
            .Select(argument => argument["--conversation=".Length..])
            .FirstOrDefault(Ids.IsSessionId);
    }

    /// <summary>
    ///     The folder it runs on (<c>--gemini_dir</c>, also <c>-gemini_dir</c> and the value as the next argument, as Go's
    ///     flag package takes it); null for its own folder (~/.gemini).
    /// </summary>
    public static string? GeminiDir(IReadOnlyList<string>? arguments)
    {
        if (arguments is null) return null;

        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            var name = CommandLineArgs.FlagName(argument).TrimStart('-');
            if (!argument.StartsWith('-') || name != "gemini_dir") continue;

            var value = argument.Contains('=') ? argument[(argument.IndexOf('=') + 1)..] :
                i + 1 < arguments.Count ? arguments[i + 1] : null;
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        return null;
    }
}