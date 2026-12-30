using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.WinUI.Components.Folders.Helpers;

/// <summary>
///     A mapping's own patterns as a text box shows them, one a line: the lines read back (blank ones and spaces at the
///     ends left out, each pattern once, in order), and the first line that is not a pattern Mutagen would read
///     (<see cref="FolderIgnores.IsValid" />), so the save can be refused before the backend is asked.
/// </summary>
public static class IgnoreLines
{
    public static string Text(IReadOnlyList<string> patterns)
    {
        return string.Join("\n", patterns);
    }

    /// <summary>The patterns, one a line: a line ends in "\n", "\r\n" or "\r" (WinUI's TextBox keeps its breaks as "\r").</summary>
    public static IReadOnlyList<string> Patterns(string? text)
    {
        return (text ?? "").Split(['\r', '\n'])
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The first pattern that does not read; null when every one does.</summary>
    public static string? FirstInvalid(IReadOnlyList<string> patterns)
    {
        return patterns.FirstOrDefault(pattern => !FolderIgnores.IsValid(pattern));
    }
}
