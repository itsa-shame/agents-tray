using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.History;

/// <summary>
///     The history's values (docs/toolkit-history/PLAN.md, T1): an entry's value as <see cref="ToolkitItemFile" />
///     writes it, in a file named by the hash of that text, written once however many records name it.
/// </summary>
internal sealed class JournalValues(string folder)
{
    /// <summary>The value's hash, and its file written unless it is there.</summary>
    public string Put(ToolkitItem item)
    {
        var text = ToolkitItemFile.Write(item);
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        var file = FileOf(hash);
        if (!File.Exists(file)) SharedFile.WriteAllTextAtomic(file, text);
        return hash;
    }

    /// <summary>The value of the hash; null when its file is gone.</summary>
    /// <exception cref="IOException">The file is there but not understood.</exception>
    public ToolkitItem? Get(string hash)
    {
        var file = FileOf(hash);
        if (!File.Exists(file)) return null;

        try
        {
            return ToolkitItemFile.Read(SharedFile.ReadAllText(file));
        }
        catch (Exception error) when (error is System.Text.Json.JsonException or FormatException
                                          or InvalidOperationException)
        {
            throw new IOException($"The history's value {hash} is not understood: {error.Message}", error);
        }
    }

    /// <summary>Removes every value whose hash is not kept.</summary>
    /// <returns>How many were removed.</returns>
    public int RemoveExcept(IReadOnlySet<string> kept)
    {
        if (!Directory.Exists(folder)) return 0;

        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
            if (!kept.Contains(Path.GetFileNameWithoutExtension(file)) && SharedFile.TryDelete(file))
                removed++;

        return removed;
    }

    private string FileOf(string hash)
    {
        if (hash.Length != 64 || !hash.All(char.IsAsciiHexDigitLower))
            throw new ArgumentException($"'{hash}' is no value's hash.", nameof(hash));

        return Path.Combine(folder, hash + ".json");
    }
}
