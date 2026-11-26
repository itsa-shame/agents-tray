namespace AgentsTray.Core.Launch;

/// <summary>POSIX shell quoting: one single-quoted word per value, so nothing in it is interpreted.</summary>
public static class ShellQuote
{
    public static string Posix(string value) => "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    public static string Join(IEnumerable<string> values) => string.Join(' ', values.Select(Posix));
}
