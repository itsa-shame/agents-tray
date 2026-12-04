using AgentsTray.Core.Services.Launch.Commands;

namespace AgentsTray.Core.Services.Installations.Freeze;

/// <summary>
///     The text of the files that give the user's sessions an environment variable: systemd's
///     <c>~/.config/environment.d/*.conf</c> (Linux desktops) and a marked block in a shell profile (macOS
///     <c>~/.zprofile</c>).
/// </summary>
public static class EnvironmentFiles
{
    /// <summary>The file's lines without line endings and without the empty line after the last ending.</summary>
    private static IReadOnlyList<string> Lines(string? text)
    {
        if (string.IsNullOrEmpty(text)) return [];

        var lines = text.ReplaceLineEndings("\n").Split('\n').ToList();
        if (lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

        return lines;
    }

    /// <summary><c>NAME=value</c> lines, one per variable, in a file of the app's own.</summary>
    public static class EnvironmentD
    {
        public static string? Get(string? text, string name)
        {
            return Lines(text).Select(line => Split(line, name)).FirstOrDefault(value => value is not null);
        }

        public static string With(string? text, string name, string value)
        {
            var lines = Lines(text).Where(line => Split(line, name) is null).ToList();
            lines.Add($"{name}={value}");
            return string.Join('\n', lines) + "\n";
        }

        public static string Without(string? text, string name)
        {
            var lines = Lines(text).Where(line => Split(line, name) is null).ToList();
            return lines.Count == 0 ? "" : string.Join('\n', lines) + "\n";
        }

        private static string? Split(string line, string name)
        {
            return line.StartsWith(name + "=", StringComparison.Ordinal) ? line[(name.Length + 1)..].Trim() : null;
        }
    }

    /// <summary>
    ///     <c>export NAME='value'</c> lines between <c># &gt;&gt;&gt; agents-tray &gt;&gt;&gt;</c> and
    ///     <c># &lt;&lt;&lt; agents-tray &lt;&lt;&lt;</c>; the rest of the profile is never touched, and the block goes when
    ///     its last line does.
    /// </summary>
    public static class Profile
    {
        public const string Begin = "# >>> agents-tray >>>";
        public const string End = "# <<< agents-tray <<<";

        public static string? Get(string? text, string name)
        {
            return Block(Lines(text)).Inside.Select(line => Value(line, name))
                .FirstOrDefault(value => value is not null);
        }

        public static string With(string? text, string name, string value)
        {
            var (before, inside, after) = Block(Lines(text));
            var lines = inside.Where(line => Value(line, name) is null)
                .Append($"export {name}={ShellQuote.Posix(value)}").ToList();
            return Compose(before, lines, after);
        }

        public static string Without(string? text, string name)
        {
            var (before, inside, after) = Block(Lines(text));
            return Compose(before, inside.Where(line => Value(line, name) is null).ToList(), after);
        }

        private static string Compose(IReadOnlyList<string> before, IReadOnlyList<string> inside,
            IReadOnlyList<string> after)
        {
            var head = before.ToList();
            while (head.Count > 0 && head[^1].Length == 0) head.RemoveAt(head.Count - 1);

            var parts = new List<string>(head);
            if (inside.Count > 0)
            {
                if (head.Count > 0) parts.Add("");

                parts.Add(Begin);
                parts.AddRange(inside);
                parts.Add(End);
            }

            parts.AddRange(after);
            return parts.Count == 0 ? "" : string.Join('\n', parts) + "\n";
        }

        private static (IReadOnlyList<string> Before, IReadOnlyList<string> Inside, IReadOnlyList<string> After) Block(
            IReadOnlyList<string> lines)
        {
            var begin = lines.ToList().IndexOf(Begin);
            var end = begin < 0 ? -1 : lines.ToList().FindIndex(begin, line => line == End);
            if (begin < 0 || end < 0) return (lines, [], []);

            return (lines.Take(begin).ToList(), lines.Skip(begin + 1).Take(end - begin - 1).ToList(),
                lines.Skip(end + 1).ToList());
        }

        private static string? Value(string line, string name)
        {
            var prefix = $"export {name}=";
            return line.StartsWith(prefix, StringComparison.Ordinal)
                ? line[prefix.Length..].Trim().Trim('\'', '"')
                : null;
        }
    }
}