using System.Text;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>Words joined into one Windows command line, each read back unchanged by the C runtime's rules.</summary>
internal static class WindowsCommandLine
{
    public static string Of(IEnumerable<string> words)
    {
        return string.Join(' ', words.Select(Quote));
    }

    private static string Quote(string word)
    {
        if (word.Length > 0 && word.IndexOfAny([' ', '\t', '"']) < 0) return word;

        var quoted = new StringBuilder("\"");
        var backslashes = 0;
        foreach (var c in word)
        {
            if (c == '\\')
            {
                backslashes++;
                continue;
            }

            quoted.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes).Append(c);
            backslashes = 0;
        }

        return quoted.Append('\\', backslashes * 2).Append('"').ToString();
    }
}
