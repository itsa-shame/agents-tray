using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Sessions.Claude;

namespace AgentsToolkit.Core.Services.Sessions.Helpers;

/// <summary>Folders the user recently worked in, from Claude Code's prompt history.</summary>
public static class RecentFolders
{
    private const int DefaultTailBytes = 256 * 1024;

    public static IReadOnlyList<string> FromHistory(IEnumerable<string> historyLines, int max,
        Func<string, bool> exists)
    {
        var lines = historyLines.ToList();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var folders = new List<string>();
        for (var i = lines.Count - 1; i >= 0 && folders.Count < max; i--)
        {
            using var document = JsonRead.TryParse(lines[i]);
            var project = document is null ? null : SessionFileParser.CleanPath(document.RootElement.Str("project"));
            if (!string.IsNullOrEmpty(project) && !seen.Contains(project) && exists(project))
            {
                seen.Add(project);
                folders.Add(project);
            }
        }

        return folders;
    }

    public static IReadOnlyList<string> Read(string historyPath, int max, Func<string, bool> exists,
        int tailBytes = DefaultTailBytes)
    {
        try
        {
            return FromHistory(TailReader.Read(historyPath, tailBytes).Lines, max, exists);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}