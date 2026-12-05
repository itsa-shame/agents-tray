using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsTray.Sandbox;

/// <summary>
///     The user's environment variables as the sandbox keeps them (<c>userEnvironment</c> in the file
///     AGENTS_TRAY_SANDBOX names: one JSON object), where a stand-in writes what the real tool writes into
///     HKCU\Environment or a shell profile (WinGet's PATH entries).
/// </summary>
public static class SandboxUserEnvironment
{
    /// <summary>Appends <paramref name="folder" /> to the user's <c>Path</c>; false when it is there already or there is no file.</summary>
    public static bool AddToPath(string folder)
    {
        if (FileOf() is not { } file) return false;

        var variables = Read(file);
        var path = variables["Path"]?.GetValue<string>() ?? "";
        var entries = path.Split(';', StringSplitOptions.RemoveEmptyEntries);
        if (entries.Contains(folder, StringComparer.OrdinalIgnoreCase)) return false;

        variables["Path"] = string.Join(';', entries.Append(folder));
        AtomicFile.Write(file, variables.ToJsonString());
        return true;
    }

    private static string? FileOf()
    {
        try
        {
            var sandbox = Environment.GetEnvironmentVariable(SandboxHome.SandboxVariable);
            if (string.IsNullOrEmpty(sandbox) || !File.Exists(sandbox)) return null;

            return JsonNode.Parse(File.ReadAllText(sandbox))?["userEnvironment"]?.GetValue<string>();
        }
        catch (Exception error) when (error is IOException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static JsonObject Read(string file)
    {
        try
        {
            return File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? [] : [];
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            return [];
        }
    }
}
