using System.Text.Json;
using AgentsToolkit.Core.Services.FolderSync.Models;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Reads <c>mutagen sync list --template '{{ json . }}'</c>: an array of sessions (Mutagen 0.18's API models). Lenient:
///     a field that is missing or of another type reads as its default; the counts are missing until a side was scanned.
/// </summary>
public static class MutagenJson
{
    /// <exception cref="JsonException">The text is not a JSON array.</exception>
    public static IReadOnlyList<MutagenSession> Sessions(string text)
    {
        var start = text.IndexOf('[');
        if (start < 0) throw new JsonException("Mutagen's list is not a JSON array.");

        using var document = JsonDocument.Parse(text.AsMemory(start));
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new JsonException("Mutagen's list is not a JSON array.");

        return document.RootElement.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object)
            .Select(Session).ToList();
    }

    private static MutagenSession Session(JsonElement item)
    {
        return new MutagenSession(Text(item, "name") ?? "", Text(item, "status") ?? "", Endpoint(item, "alpha"),
            Endpoint(item, "beta"))
        {
            Identifier = Text(item, "identifier") ?? "",
            Paused = Bool(item, "paused"),
            LastError = Text(item, "lastError"),
            SuccessfulCycles = Long(item, "successfulCycles"),
            Labels = Labels(item),
            Conflicts = Array(item, "conflicts").Select(Conflict).ToList(),
            Ignores = Object(item, "ignore") is { } ignore
                ? Array(ignore, "paths").Where(p => p.ValueKind == JsonValueKind.String).Select(p => p.GetString()!).ToList()
                : []
        };
    }

    private static MutagenEndpoint Endpoint(JsonElement session, string name)
    {
        if (Object(session, name) is not { } side) return new MutagenEndpoint(false, false);

        return new MutagenEndpoint(Bool(side, "connected"), Bool(side, "scanned"))
        {
            Files = Long(side, "files"),
            TotalFileSize = Long(side, "totalFileSize"),
            ScanProblems = Array(side, "scanProblems").Select(Problem).ToList(),
            TransitionProblems = Array(side, "transitionProblems").Select(Problem).ToList(),
            Staging = Object(side, "stagingProgress") is { } staging
                ? new MutagenStaging(Text(staging, "path") ?? "", Long(staging, "receivedFiles"),
                    Long(staging, "expectedFiles"), Long(staging, "totalReceivedSize"))
                : null
        };
    }

    private static MutagenProblem Problem(JsonElement problem)
    {
        return new MutagenProblem(Text(problem, "path") ?? "", Text(problem, "error") ?? "");
    }

    private static MutagenConflict Conflict(JsonElement conflict)
    {
        return new MutagenConflict(Text(conflict, "root") ?? "", Array(conflict, "alphaChanges").Select(Change).ToList(),
            Array(conflict, "betaChanges").Select(Change).ToList());
    }

    private static MutagenChange Change(JsonElement change)
    {
        return new MutagenChange(Text(change, "path") ?? "", Entry(change, "old"), Entry(change, "new"));
    }

    private static MutagenEntry? Entry(JsonElement change, string name)
    {
        return Object(change, name) is { } entry
            ? new MutagenEntry(Text(entry, "kind") ?? "") { Digest = Text(entry, "digest"), Executable = Bool(entry, "executable") }
            : null;
    }

    private static Dictionary<string, string> Labels(JsonElement session)
    {
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Object(session, "labels") is not { } found) return labels;

        foreach (var label in found.EnumerateObject())
            if (label.Value.ValueKind == JsonValueKind.String)
                labels[label.Name] = label.Value.GetString()!;
        return labels;
    }

    private static JsonElement? Object(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;
    }

    private static IEnumerable<JsonElement> Array(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object || name == "paths").ToList()
            : [];
    }

    private static string? Text(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static bool Bool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    }

    private static long Long(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
               value.TryGetInt64(out var number)
            ? number
            : 0;
    }
}
