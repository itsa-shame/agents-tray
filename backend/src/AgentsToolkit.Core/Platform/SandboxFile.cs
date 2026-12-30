using System.Collections.Frozen;
using System.Text.Json;

namespace AgentsToolkit.Core.Platform;

/// <summary>
///     A test sandbox's description (<c>sandbox.json</c>, written by the end-to-end harness), read into the
///     <see cref="Machine" /> a test build uses:
///     <code>
///     {
///       "home": "/tmp/sbx/home", "localAppData": "...", "appData": "...", "programFiles": "...",
///       "userEnvironment": "/tmp/sbx/user-environment.json", "systemRoot": "/tmp/sbx/system",
///       "urls": { "https://registry.npmjs.org/": "http://127.0.0.1:41234/feeds/npm/" },
///       "blockOtherUrls": true,
///       "programs": { "/usr/bin/osascript": "/tmp/sbx/bin/osascript" }
///     }
///     </code>
///     The folders must be full paths. Only processes started with <see cref="Machine.SandboxVariable" /> set to the same
///     file count as agents, and the registry is left alone.
/// </summary>
public static class SandboxFile
{
    /// <exception cref="InvalidDataException">The file is missing, not JSON, or lacks a folder.</exception>
    public static Machine Load(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"The sandbox file {path} cannot be read: {error.Message}", error);
        }

        return Parse(text, path);
    }

    /// <summary>The machine <paramref name="json" /> describes; <paramref name="path" /> is the file's own path.</summary>
    public static Machine Parse(string json, string path)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw Invalid(path, "it is not a JSON object");

            return new Machine(Folder(root, "home", path), Folder(root, "localAppData", path),
                Folder(root, "appData", path), Folder(root, "programFiles", path))
            {
                Urls = new UrlRewrite(Map(root, "urls", path).Select(pair => new UrlPrefix(pair.Key, pair.Value)).ToList(),
                    !root.TryGetProperty("blockOtherUrls", out var block) || block.ValueKind != JsonValueKind.False),
                Programs = Map(root, "programs", path).ToFrozenDictionary(StringComparer.Ordinal),
                UserEnvironmentFile = OptionalFolder(root, "userEnvironment", path),
                SystemRoot = OptionalFolder(root, "systemRoot", path) ?? "/",
                Processes = new ProcessScope(Machine.SandboxVariable, path),
                ReadsRegistry = false
            };
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"The sandbox file {path} is not valid JSON: {error.Message}", error);
        }
    }

    private static string Folder(JsonElement root, string name, string path)
    {
        return OptionalFolder(root, name, path) ?? throw Invalid(path, $"'{name}' is missing");
    }

    private static string? OptionalFolder(JsonElement root, string name, string path)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String || !Path.IsPathFullyQualified(value.GetString()!))
            throw Invalid(path, $"'{name}' must be a full path");

        return value.GetString();
    }

    private static Dictionary<string, string> Map(JsonElement root, string name, string path)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return map;
        if (value.ValueKind != JsonValueKind.Object) throw Invalid(path, $"'{name}' must be an object");

        foreach (var entry in value.EnumerateObject())
            map[entry.Name] = entry.Value.ValueKind == JsonValueKind.String
                ? entry.Value.GetString()!
                : throw Invalid(path, $"'{name}.{entry.Name}' must be a string");

        return map;
    }

    private static InvalidDataException Invalid(string path, string problem)
    {
        return new InvalidDataException($"The sandbox file {path} is not usable: {problem}.");
    }
}
