using System.Text;

namespace AgentsToolkit.Core.IO;

/// <summary>Reads the last part of a text file that other programs keep appending to.</summary>
internal static class TailReader
{
    public static (IReadOnlyList<string> Lines, long Size) Read(string path, int maxBytes)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var size = stream.Length;
        var start = Math.Max(0, size - maxBytes);
        stream.Seek(start, SeekOrigin.Begin);
        var buffer = new byte[size - start];
        stream.ReadExactly(buffer);
        var lines = Encoding.UTF8.GetString(buffer)
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .ToList();
        // A slice that starts mid-file starts mid-line.
        return (start > 0 && lines.Count > 0 ? lines[1..] : lines, size);
    }
}