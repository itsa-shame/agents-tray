using AgentsTray.Core.IO;

namespace AgentsTray.Core.Settings;

/// <summary>
/// Puts the helper the macOS app bundle carries (<c>Contents/Helpers/agents-tray-cli</c>) at its stable path,
/// <c>&lt;data&gt;/bin/agents-tray-cli</c>, which terminals and the agents' settings files name: that path stays the same
/// when the app is moved or replaced. A copy with the bundled file's size and modification time is current; anything
/// else is replaced.
/// </summary>
public static class HelperCopy
{
    private const UnixFileMode Executable =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
        UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
        UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    public static bool IsCurrent(string source, string target)
    {
        var bundled = new FileInfo(source);
        var installed = new FileInfo(target);
        return installed.Exists && installed.Length == bundled.Length && installed.LastWriteTimeUtc == bundled.LastWriteTimeUtc;
    }

    /// <summary>
    /// Copies <paramref name="source"/> to <paramref name="target"/> unless that is current; true when it copied. The
    /// copy is written next to the target and renamed over it: agents still running the old file keep it, and macOS never
    /// sees a signed executable change in place. Only the bytes are copied, so no quarantine mark of a downloaded archive
    /// comes along.
    /// </summary>
    /// <exception cref="FileNotFoundException">There is no <paramref name="source"/>; the target is left as it is.</exception>
    /// <exception cref="IOException">The copy could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The target's folder is not writable.</exception>
    public static bool Refresh(string source, string target)
    {
        var bundled = new FileInfo(source);
        if (!bundled.Exists)
        {
            throw new FileNotFoundException("The app bundle has no helper.", source);
        }

        if (IsCurrent(source, target))
        {
            return false;
        }

        var folder = Path.GetDirectoryName(target) ?? throw new ArgumentException("The path has no folder.", nameof(target));
        Directory.CreateDirectory(folder);
        var temporary = Path.Combine(folder, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}");
        try
        {
            using (var input = bundled.OpenRead())
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                input.CopyTo(output);
            }

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(temporary, Executable);
            }

            File.SetLastWriteTimeUtc(temporary, bundled.LastWriteTimeUtc);
            File.Move(temporary, target, overwrite: true);
            return true;
        }
        finally
        {
            SharedFile.TryDelete(temporary);
        }
    }
}
