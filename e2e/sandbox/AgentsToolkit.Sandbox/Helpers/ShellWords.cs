using System.Text;

namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>
///     Splits a POSIX shell command line into words the way <c>sh</c> does for plain commands: single quotes keep
///     everything, double quotes keep everything but <c>\"</c> and <c>\\</c>, a backslash outside quotes keeps the next
///     character; operators such as <c>&amp;&amp;</c> come out as words of their own when spaced, as the app writes them.
/// </summary>
public static class ShellWords
{
    public static IReadOnlyList<string> Split(string line)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        var inWord = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            switch (c)
            {
                case ' ' or '\t' or '\n':
                    if (inWord) words.Add(word.ToString());
                    word.Clear();
                    inWord = false;
                    break;
                case '\'':
                    inWord = true;
                    var end = line.IndexOf('\'', i + 1);
                    if (end < 0) throw new FormatException("An unterminated single quote.");
                    word.Append(line, i + 1, end - i - 1);
                    i = end;
                    break;
                case '"':
                    inWord = true;
                    i = ReadDoubleQuoted(line, i + 1, word);
                    break;
                case '\\' when i + 1 < line.Length:
                    inWord = true;
                    word.Append(line[++i]);
                    break;
                default:
                    inWord = true;
                    word.Append(c);
                    break;
            }
        }

        if (inWord) words.Add(word.ToString());
        return words;
    }

    /// <summary>Appends a double-quoted part from <paramref name="start" />; returns the index of its closing quote.</summary>
    private static int ReadDoubleQuoted(string line, int start, StringBuilder word)
    {
        for (var i = start; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"') return i;
            if (c == '\\' && i + 1 < line.Length && line[i + 1] is '"' or '\\' or '$' or '`')
            {
                word.Append(line[++i]);
                continue;
            }

            word.Append(c);
        }

        throw new FormatException("An unterminated double quote.");
    }
}
