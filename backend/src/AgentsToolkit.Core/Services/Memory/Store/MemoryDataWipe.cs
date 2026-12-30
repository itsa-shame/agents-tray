namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     Empties the stopped store's data folder of what the store's own <c>reset</c> empties (ai-memory 3.7.5): the
///     index, the pages with their history, the raw data. Not by that command: it refuses while any other process of
///     the store runs, and every open session of a connected agent keeps one, its MCP bridge, which has no file of
///     the data open. The configuration, the port and the root token stay, as do the bridges, which find the store
///     again when it is back.
/// </summary>
public static class MemoryDataWipe
{
    /// <summary>The index first: were a file of it still in use, nothing else would be gone yet.</summary>
    private static readonly string[] Folders = ["db", "wiki", "raw"];

    // Hidden files are listed too (the pages' history is a git repository); a link is removed, never followed.
    private static readonly EnumerationOptions Everything = new()
        { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };

    /// <exception cref="IOException">A file is in use.</exception>
    /// <exception cref="UnauthorizedAccessException">A file is in use, or may not be removed.</exception>
    public static void Run(MemoryFiles files)
    {
        foreach (var name in Folders)
        {
            var folder = new DirectoryInfo(Path.Combine(files.DataDir, name));
            if (!folder.Exists) continue;

            // Git's objects are read-only files, which Windows does not remove.
            foreach (var file in folder.EnumerateFiles("*", Everything).Where(file => file.IsReadOnly)) file.IsReadOnly = false;
            foreach (var entry in folder.EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0 }))
                if (entry is DirectoryInfo child && child.LinkTarget is null) child.Delete(true);
                else entry.Delete();
        }
    }
}
