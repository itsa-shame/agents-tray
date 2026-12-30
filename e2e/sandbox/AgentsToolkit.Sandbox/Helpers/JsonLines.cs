using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>
///     JSON Lines files the agents append to (transcripts, rollouts, histories): one line per call, <c>\n</c>-ended as the
///     agents end theirs, the file shared with readers. Whole files are replaced through Core's SharedFile.
/// </summary>
public static class JsonLines
{
    public static void Append(string path, JsonNode line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        using var writer = new StreamWriter(stream);
        writer.Write(line.ToJsonString() + "\n");
    }
}
