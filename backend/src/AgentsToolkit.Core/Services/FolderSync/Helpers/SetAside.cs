using System.Globalization;

namespace AgentsToolkit.Core.Services.FolderSync.Helpers;

/// <summary>
///     A conflict's losing side moved aside, never deleted (docs/protocol/types.md, FolderResolution): the path of a
///     synchronized folder renamed into <c>&lt;aside&gt;/&lt;time&gt;/&lt;path&gt;</c> on the same machine. A rename is
///     atomic and keeps everything; the synchronization then carries the kept side over.
/// </summary>
public static class SetAside
{
    /// <summary>Where the path went.</summary>
    /// <param name="root">The synchronized folder.</param>
    /// <param name="relative">The conflict's path, relative, <c>/</c> between parts.</param>
    /// <param name="aside">The mapping's backup folder.</param>
    /// <exception cref="ArgumentException">The path leaves the folder or is empty.</exception>
    /// <exception cref="FileNotFoundException">Nothing is at the path (that side has nothing to move aside).</exception>
    /// <exception cref="IOException">The rename failed.</exception>
    public static string Move(string root, string relative, string aside, DateTimeOffset now)
    {
        if (!IsInside(relative)) throw new ArgumentException($"Not a path inside the folder: {relative}", nameof(relative));

        var parts = relative.Split('/', StringSplitOptions.RemoveEmptyEntries);

        var source = Path.Combine([root, .. parts]);
        if (!File.Exists(source) && !Directory.Exists(source))
            throw new FileNotFoundException($"Nothing is at {relative} on this side.", source);

        var stamp = now.UtcDateTime.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        var target = Path.Combine([aside, stamp, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (Directory.Exists(source)) Directory.Move(source, target);
        else File.Move(source, target);
        return target;
    }

    /// <summary>A path as a conflict names it: relative, <c>/</c> between parts, nothing that leaves the folder.</summary>
    public static bool IsInside(string? relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || relative.StartsWith('/')) return false;

        var parts = relative.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 && !parts.Any(part => part is "." or ".." || part.Contains('\\') || part.Contains(':'));
    }
}
