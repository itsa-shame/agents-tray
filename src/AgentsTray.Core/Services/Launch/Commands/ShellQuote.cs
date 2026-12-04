namespace AgentsTray.Core.Services.Launch.Commands;

/// <summary>POSIX shell quoting: one single-quoted word per value, so nothing in it is interpreted.</summary>
public static class ShellQuote
{
    public static string Posix(string value)
    {
        return "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    }

    public static string Join(IEnumerable<string> values)
    {
        return string.Join(' ', values.Select(Posix));
    }
}