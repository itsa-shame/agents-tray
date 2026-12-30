using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>A program file on PATH, by its exact file name (Windows: with its extension, <c>wt.exe</c>).</summary>
public static class Executables
{
    /// <summary>The first PATH entry holding <paramref name="fileName" />; a full path is taken as it is when the file is there.</summary>
    public static string? OnPath(HostOs os, string fileName, string? pathVariable)
    {
        if (Host.IsFullPath(os, fileName)) return File.Exists(fileName) ? fileName : null;

        return (pathVariable ?? "").Split(Host.PathListSeparator(os), StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Trim().Trim('"'))
            .Where(entry => entry.Length > 0)
            .Select(entry => SafeCombine(entry, fileName))
            .FirstOrDefault(candidate => candidate is not null && File.Exists(candidate));
    }

    private static string? SafeCombine(string folder, string fileName)
    {
        try
        {
            return Path.Combine(folder, fileName);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
