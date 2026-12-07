using System.Text;

namespace AgentsTray.Linux.Codegen;

/// <summary>C# names in Python's spelling.</summary>
internal static class Naming
{
    private static readonly HashSet<string> Keywords =
    [
        "False", "None", "True", "and", "as", "assert", "async", "await", "break", "class", "continue", "def", "del",
        "elif", "else", "except", "finally", "for", "from", "global", "if", "import", "in", "is", "lambda", "match",
        "nonlocal", "not", "or", "pass", "raise", "return", "try", "while", "with", "yield"
    ];

    /// <summary>DataDir → data_dir, URLs → urls, ProtectedToken → protected_token; a keyword gets a trailing underscore.</summary>
    public static string Snake(string name)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c))
            {
                var previousLower = i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1]));
                var nextLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                var previousUpper = i > 0 && char.IsUpper(name[i - 1]);
                if (i > 0 && (previousLower || (previousUpper && nextLower))) builder.Append('_');
                builder.Append(char.ToLowerInvariant(c));
            }
            else
            {
                builder.Append(c);
            }
        }

        var snake = builder.ToString();
        return Keywords.Contains(snake) ? snake + "_" : snake;
    }

    public static string UpperSnake(string name)
    {
        return Snake(name).TrimEnd('_').ToUpperInvariant();
    }

    /// <summary>The first letter in lower case: a method's or parameter's name on the wire.</summary>
    public static string Camel(string name)
    {
        return name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];
    }
}
