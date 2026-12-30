using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>
///     Linux: the icon of a program, from the desktop entry (freedesktop's .desktop files) whose Exec starts it — a name
///     in the icon theme or an image's path, as the entry gives it.
/// </summary>
public static class DesktopEntries
{
    /// <summary>The icons by program name (Exec's first word, its file name), the first entry of a name winning.</summary>
    public static IReadOnlyDictionary<string, string> Icons(Machine machine)
    {
        var icons = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Folders(machine).SelectMany(Files))
            if (Read(file) is var (program, icon))
                icons.TryAdd(program, icon);

        return icons;
    }

    /// <summary>The entry's program and icon; null when it lacks either or cannot be read.</summary>
    public static (string Program, string Icon)? Parse(IEnumerable<string> lines)
    {
        string? exec = null, icon = null;
        var inEntry = false;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.StartsWith('['))
            {
                if (inEntry) break;

                inEntry = line == "[Desktop Entry]";
                continue;
            }

            if (!inEntry) continue;

            if (line.StartsWith("Exec=", StringComparison.Ordinal)) exec ??= line[5..];
            else if (line.StartsWith("Icon=", StringComparison.Ordinal)) icon ??= line[5..].Trim();
        }

        var program = exec?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim('"');
        return program is { Length: > 0 } && icon is { Length: > 0 } ? (Path.GetFileName(program), icon) : null;
    }

    private static (string Program, string Icon)? Read(string file)
    {
        try
        {
            return Parse(File.ReadLines(file).Take(200));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static IEnumerable<string> Folders(Machine machine)
    {
        var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data
            ? data
            : Path.Combine(machine.Home, ".local", "share");
        var dataDirs = (Environment.GetEnvironmentVariable("XDG_DATA_DIRS") is { Length: > 0 } dirs
                ? dirs
                : "/usr/local/share:/usr/share")
            .Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Select(dir => Path.Combine(machine.SystemRoot, dir.TrimStart('/')));
        return new[] { dataHome, Path.Combine(dataHome, "flatpak", "exports", "share") }
            .Concat(dataDirs)
            .Append(Path.Combine(machine.SystemRoot, "var", "lib", "flatpak", "exports", "share"))
            .Select(folder => Path.Combine(folder, "applications"))
            .Append(Path.Combine(machine.SystemRoot, "var", "lib", "snapd", "desktop", "applications"))
            .Distinct();
    }

    private static IEnumerable<string> Files(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder, "*.desktop") : [];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
