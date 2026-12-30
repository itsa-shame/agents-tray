namespace AgentsToolkit.Core.IO;

/// <summary>
///     A folder only its owner may enter (0700 on macOS and Linux; Windows' per-user folders already are): a server's
///     data folder, the tray's SSH files. Its parents are made as usual.
/// </summary>
public static class PrivateFolder
{
    public const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>Creates the folder 0700, or narrows one that exists to 0700.</summary>
    /// <exception cref="IOException">The folder cannot be made or changed.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder belongs to someone else.</exception>
    public static void Ensure(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(path);
            return;
        }

        if (Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path)) is { Length: > 0 } parent)
            Directory.CreateDirectory(parent);
        if (!Directory.Exists(path)) Directory.CreateDirectory(path, OwnerOnly);
        if (File.GetUnixFileMode(path) != OwnerOnly) File.SetUnixFileMode(path, OwnerOnly);
    }
}
