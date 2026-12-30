using System.Buffers;
using System.Text;
using System.Text.Json;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Persistence.Entities.Machines;

/// <summary>
///     folder_mappings: a local folder and its copy on a server, by machine and local folder; removed with its machine.
///     The ignore patterns (a JSON array) and the refs of the last exchange (a JSON object, ref → object id) are a column
///     each: they are read and written whole, and an exchange rewrites only its row.
/// </summary>
internal sealed class FolderMappingEntity
{
    public required string MachineId { get; set; }

    public required string LocalFolder { get; set; }

    public required string ServerFolder { get; set; }

    /// <summary>The ignore patterns as a JSON array of strings.</summary>
    public string Ignores { get; set; } = EmptyArray;

    public required string LineEndings { get; set; }

    /// <summary>The refs of the last exchange as a JSON object of ref names and object ids.</summary>
    public string ExchangedRefs { get; set; } = EmptyObject;

    private const string EmptyArray = "[]";
    private const string EmptyObject = "{}";

    /// <summary>
    ///     The mapping; null for an id that is not a server's or a folder that is not a full path. A pattern, ref or line
    ///     ending that does not read is dropped (or falls back to none), as are lists that are not JSON.
    /// </summary>
    public FolderMapping? ToFolderMapping()
    {
        if (!MachineIds.IsServerId(MachineId) || ValueChecks.FullPath(LocalFolder) is null ||
            !FolderMapping.IsServerFolder(ServerFolder))
            return null;

        return new FolderMapping(MachineId, LocalFolder, ServerFolder)
        {
            Ignores = ReadIgnores(Ignores),
            LineEndings = LineEndingChoices.Parse(LineEndings) ?? LineEndingChoice.None,
            ExchangedRefs = ReadRefs(ExchangedRefs)
        };
    }

    public static FolderMappingEntity From(FolderMapping mapping)
    {
        return new FolderMappingEntity
        {
            MachineId = mapping.MachineId,
            LocalFolder = mapping.LocalFolder,
            ServerFolder = mapping.ServerFolder,
            Ignores = WriteIgnores(mapping.Ignores),
            LineEndings = LineEndingChoices.Code(mapping.LineEndings),
            ExchangedRefs = WriteRefs(mapping.ExchangedRefs)
        };
    }

    private static IReadOnlyList<string> ReadIgnores(string json)
    {
        var patterns = new List<string>();
        if (Parse(json, JsonValueKind.Array) is not { } document) return patterns;

        using (document)
        {
            foreach (var item in document.RootElement.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { } pattern &&
                    FolderMapping.IsPattern(pattern) && patterns.Count < FolderMapping.MaxIgnores)
                    patterns.Add(pattern);
        }

        return patterns.Distinct(StringComparer.Ordinal).ToList();
    }

    private static IReadOnlyDictionary<string, string> ReadRefs(string json)
    {
        var refs = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Parse(json, JsonValueKind.Object) is not { } document) return refs;

        using (document)
        {
            foreach (var entry in document.RootElement.EnumerateObject())
                if (entry.Value.ValueKind == JsonValueKind.String && entry.Value.GetString() is { } id &&
                    FolderMapping.IsRef(entry.Name) && FolderMapping.IsObjectId(id) && refs.Count < FolderMapping.MaxRefs)
                    refs[entry.Name] = id;
        }

        return refs;
    }

    private static string WriteIgnores(IReadOnlyList<string> patterns)
    {
        return Write(writer =>
        {
            writer.WriteStartArray();
            foreach (var pattern in patterns) writer.WriteStringValue(pattern);
            writer.WriteEndArray();
        });
    }

    /// <summary>In ref order, so that the same refs always make the same text.</summary>
    private static string WriteRefs(IReadOnlyDictionary<string, string> refs)
    {
        return Write(writer =>
        {
            writer.WriteStartObject();
            foreach (var (name, id) in refs.OrderBy(entry => entry.Key, StringComparer.Ordinal))
                writer.WriteString(name, id);
            writer.WriteEndObject();
        });
    }

    private static string Write(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer)) write(writer);

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>The column's JSON when it is of the expected kind; null when it does not read.</summary>
    private static JsonDocument? Parse(string json, JsonValueKind kind)
    {
        try
        {
            var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == kind) return document;

            document.Dispose();
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
