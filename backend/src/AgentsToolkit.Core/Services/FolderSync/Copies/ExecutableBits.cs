using AgentsToolkit.Core.Services.FolderSync.Git;

namespace AgentsToolkit.Core.Services.FolderSync.Copies;

/// <summary>
///     The executable bit set on the files git records as executable (mode 100755) that lack it: a script made on Windows
///     arrives without one (Mutagen's files from Windows are 0600), so <c>git status</c> on the server would list it as
///     changed and the script would not run (S5). Mutagen keeps a bit set on the server through later edits. Only where
///     the file system has the bit.
/// </summary>
public static class ExecutableBits
{
    /// <returns>The files given the bit.</returns>
    public static IReadOnlyList<string> Apply(string folder, GitRunner git)
    {
        if (OperatingSystem.IsWindows()) return [];

        var listed = git.Run(folder, GitRunner.ShortLimit, ["ls-files", "-s", "-z"]);
        if (!listed.Succeeded) return [];

        var fixedFiles = new List<string>();
        foreach (var entry in listed.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var tab = entry.IndexOf('\t');
            if (tab < 0 || !entry.StartsWith("100755 ", StringComparison.Ordinal)) continue;

            var path = Path.Combine(folder, entry[(tab + 1)..]);
            if (Give(path)) fixedFiles.Add(entry[(tab + 1)..]);
        }

        return fixedFiles;
    }

    private static bool Give(string path)
    {
        if (OperatingSystem.IsWindows() || !File.Exists(path)) return false;

        try
        {
            var mode = File.GetUnixFileMode(path);
            if ((mode & UnixFileMode.UserExecute) != 0) return false;

            var added = UnixFileMode.UserExecute;
            if ((mode & UnixFileMode.GroupRead) != 0) added |= UnixFileMode.GroupExecute;
            if ((mode & UnixFileMode.OtherRead) != 0) added |= UnixFileMode.OtherExecute;
            File.SetUnixFileMode(path, mode | added);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
