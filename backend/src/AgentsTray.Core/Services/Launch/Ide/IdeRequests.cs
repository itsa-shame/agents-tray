using System.Globalization;
using System.Text;
using System.Text.Json;
using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;

namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     The request files the IDE helpers read (docs/protocol/ide-helpers.md): written whole (a temp file renamed into
///     place), claimed by a helper with a rename, removed by it once its terminal runs.
/// </summary>
public sealed class IdeRequests(AppPaths paths)
{
    /// <summary>
    ///     A request no helper took within this time is removed: the launch did not happen. Long enough for an IDE's first
    ///     start, whose own screens (data sharing, settings import, trusting the project) come before its helper starts;
    ///     both helpers skip requests older than this.
    /// </summary>
    public static readonly TimeSpan PickUpTime = TimeSpan.FromMinutes(3);

    public string FileOf(string id)
    {
        return Path.Combine(paths.IdeRequestsDir, id + ".json");
    }

    /// <summary>A new request's id: 32 lower-case hex digits.</summary>
    public static string NewId()
    {
        return Guid.NewGuid().ToString("N");
    }

    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder is not writable.</exception>
    public void Write(IdeRequest request)
    {
        Directory.CreateDirectory(paths.IdeRequestsDir);
        SharedFile.WriteAllTextAtomic(FileOf(request.Id), Serialize(request));
    }

    /// <summary>Whether the request is still waiting for a helper (its file not claimed or removed yet).</summary>
    public bool IsWaiting(string id)
    {
        return File.Exists(FileOf(id));
    }

    /// <summary>Removes a request no helper took; true when it was still there (a claimed one was renamed away).</summary>
    public bool Withdraw(string id)
    {
        var file = FileOf(id);
        return File.Exists(file) && SharedFile.TryDelete(file);
    }

    /// <summary>Asks the helper that runs the launch to show its terminal (<c>focus/&lt;id&gt;.json</c>).</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder is not writable.</exception>
    public void Focus(string id, DateTimeOffset now)
    {
        Directory.CreateDirectory(paths.IdeFocusDir);
        SharedFile.WriteAllTextAtomic(Path.Combine(paths.IdeFocusDir, id + ".json"),
            $$"""{"version":{{IdeRequest.Version}},"id":"{{id}}","created":"{{Stamp(now)}}"}""");
    }

    /// <summary>The request as the helpers read it (UTF-8 JSON, camelCase).</summary>
    public static string Serialize(IdeRequest request)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", IdeRequest.Version);
            writer.WriteString("id", request.Id);
            writer.WriteString("app", request.App);
            writer.WriteString("folder", request.Folder);
            writer.WriteString("title", request.Title);
            writer.WriteStartArray("command");
            foreach (var part in request.Command) writer.WriteStringValue(part);
            writer.WriteEndArray();
            writer.WriteString("created", Stamp(request.Created));
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static string Stamp(DateTimeOffset time)
    {
        return time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
    }
}
