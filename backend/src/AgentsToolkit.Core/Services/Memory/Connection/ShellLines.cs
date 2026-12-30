namespace AgentsToolkit.Core.Services.Memory.Connection;

/// <summary>
///     A program and its arguments as one command line for the shell an agent runs its hooks through: sh on macOS and
///     Linux, PowerShell for Codex on Windows, cmd.exe for the Antigravity CLI on Windows.
/// </summary>
public static class ShellLines
{
    /// <summary>For <c>sh -c</c>: every word in single quotes, a quote inside as <c>'\''</c>.</summary>
    public static string Posix(string program, IEnumerable<string> arguments)
    {
        return string.Join(' ', arguments.Prepend(program).Select(word => "'" + word.Replace("'", @"'\''") + "'"));
    }

    /// <summary>
    ///     For PowerShell: the call operator and the program in single quotes (a quote inside doubled); an argument is
    ///     quoted the same way when it is more than letters, digits and <c>-_.:/</c>.
    /// </summary>
    public static string PowerShell(string program, IEnumerable<string> arguments)
    {
        return string.Join(' ', arguments.Select(word => Plain(word) ? word : Single(word)).Prepend("& " + Single(program)));

        static string Single(string word)
        {
            return "'" + word.Replace("'", "''") + "'";
        }
    }

    /// <summary>
    ///     For <c>cmd.exe /c</c>: words as they are while none holds a space; else each such word in double quotes after
    ///     <c>call</c>, so the line does not begin with a quote (cmd strips the first and the last quote of a line that
    ///     does).
    /// </summary>
    public static string Cmd(string program, IEnumerable<string> arguments)
    {
        var words = arguments.Prepend(program).ToList();
        return words.Exists(word => word.Contains(' '))
            ? "call " + string.Join(' ', words.Select(word => word.Contains(' ') ? "\"" + word + "\"" : word))
            : string.Join(' ', words);
    }

    private static bool Plain(string word)
    {
        return word.Length > 0 && word.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or ':' or '/');
    }
}
