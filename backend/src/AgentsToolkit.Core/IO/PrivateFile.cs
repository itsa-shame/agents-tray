using System.Text;

namespace AgentsToolkit.Core.IO;

/// <summary>
///     A file only its owner may read (0600 on macOS and Linux, in a <see cref="PrivateFolder" />), replaced in one step:
///     the tray's SSH configuration and known hosts, a server's token key.
/// </summary>
public static class PrivateFile
{
    public const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>Writes a temp file beside the target (0600 from its creation), then moves it over the target.</summary>
    public static void WriteAllText(string path, string content)
    {
        Place(path, content, true);
    }

    /// <summary>
    ///     The file written whole, when there is none yet; false when one exists (another process made it first, and its
    ///     content counts).
    /// </summary>
    public static bool CreateNew(string path, string content)
    {
        return Place(path, content, false);
    }

    private static bool Place(string path, string content, bool overwrite)
    {
        var directory = Path.GetDirectoryName(path) ??
                        throw new ArgumentException("The path has no directory.", nameof(path));
        PrivateFolder.Ensure(directory);
        var temp = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = OwnerOnly;
            using (var stream = new FileStream(temp, options))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(content);
            }

            File.Move(temp, path, overwrite);
            return true;
        }
        catch (IOException) when (!overwrite && File.Exists(path))
        {
            SharedFile.TryDelete(temp);
            return false;
        }
        catch
        {
            SharedFile.TryDelete(temp);
            throw;
        }
    }

    /// <summary>Whether only the owner may read and write the file (always true on Windows, where the folder decides).</summary>
    public static bool IsOwnerOnly(string path)
    {
        return OperatingSystem.IsWindows() ||
               (File.GetUnixFileMode(path) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite |
                                              UnixFileMode.GroupExecute | UnixFileMode.OtherRead |
                                              UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) == 0;
    }
}
