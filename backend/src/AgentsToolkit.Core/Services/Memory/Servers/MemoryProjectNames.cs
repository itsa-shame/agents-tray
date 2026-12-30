using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Memory.Servers;

/// <summary>
///     The project the store files a local folder's sessions under, so that the folder's copy on a server gets the same
///     one (docs/shared-memory/PLAN.md, decision 9). The store's own program says how it sees the folder
///     (<c>hook --check-capture</c> reads the folder and its markers and contacts no store); from that, as the store
///     does: a marker's project; else the repository of its <c>upstream</c> or <c>origin</c> remote without the host,
///     '-' for '/' (<c>github.com/acme/api</c> is <c>acme-api</c>); else the folder's name.
/// </summary>
public sealed class MemoryProjectNames(MemoryFiles files, ICommandRunner runner)
{
    /// <summary>The name for a folder; the folder's own name when the program cannot be asked.</summary>
    public string Of(string folder)
    {
        var fallback = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        // Without the tray's home folder for the store: a marker of the person's own counts here as it does for an
        // agent's hooks, which run without it too.
        var asked = runner.Run(new ProcessStartSpec(files.Executable,
            ["--data-dir", files.DataDir, "hook", "--event", "session-start", "--agent", "claude-code", "--check-capture"],
            ProcessStartSpec.NoEnvironment, folder), new JsonObject { ["cwd"] = folder }.ToJsonString());
        return asked.Succeeded ? FromCheck(asked.Output, fallback) : fallback;
    }

    /// <summary>The name from the program's answer (a JSON object with a <c>scope</c>).</summary>
    public static string FromCheck(string output, string fallback)
    {
        // The answer is one line of JSON; anything the program says besides it is passed over.
        var answer = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .LastOrDefault(line => line.StartsWith('{'));
        if (answer is null) return fallback;

        try
        {
            var scope = JsonNode.Parse(answer)?["scope"];
            if (Text(scope?["project"]) is { Length: > 0 } project) return project;

            var path = (Text(scope?["identity"]) ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToList();
            return path.Count > 0 ? string.Join('-', path) : fallback;
        }
        catch (JsonException)
        {
            return fallback;
        }
    }

    private static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
