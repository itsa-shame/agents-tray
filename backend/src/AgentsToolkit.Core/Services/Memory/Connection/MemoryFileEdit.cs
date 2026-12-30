using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.Memory.Connection;

/// <summary>
///     One of an agent's files changed for the shared memory: read (a missing file is null), edited, and written back in
///     one step only when the text differs. A file the edit leaves alone is not touched, and none is made for nothing.
/// </summary>
internal static class MemoryFileEdit
{
    /// <returns>Whether the file was written.</returns>
    public static bool Apply(string path, Func<string?, string?> edit)
    {
        var existing = File.Exists(path) ? File.ReadAllText(path) : null;
        var wanted = edit(existing);
        if (wanted is null || wanted == existing) return false;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        SharedFile.WriteAllTextAtomic(path, wanted);
        return true;
    }
}
