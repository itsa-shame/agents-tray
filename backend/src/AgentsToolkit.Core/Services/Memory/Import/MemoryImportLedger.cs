using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.Memory.Import;

/// <summary>
///     What the tray imported into the shared memory (<c>&lt;data&gt;/memory/imports.json</c>): for each note file, the
///     SHA-256 of the page it was written as. A note that is the same since is not written again, so a second import
///     changes nothing; one that changed is. The store itself is never asked: it keeps every write as a version.
/// </summary>
public sealed class MemoryImportLedger(string file)
{
    public const string FileName = "imports.json";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
    private readonly Lock _gate = new();

    /// <summary>Whether the note was imported with this content.</summary>
    public bool Holds(string sourceFile, string hash)
    {
        lock (_gate)
        {
            return Read()[sourceFile] is JsonValue value && value.TryGetValue<string>(out var known) && known == hash;
        }
    }

    /// <summary>The notes written by one import, recorded together.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public void Record(IEnumerable<KeyValuePair<string, string>> imported)
    {
        lock (_gate)
        {
            var root = Read();
            foreach (var (sourceFile, hash) in imported) root[sourceFile] = hash;
            SharedFile.WriteAllTextAtomic(file, root.ToJsonString(Indented));
        }
    }

    /// <summary>The file's object; a file that is missing or not JSON starts empty (the notes are then written once more).</summary>
    private JsonObject Read()
    {
        try
        {
            return File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject root ? root : [];
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
