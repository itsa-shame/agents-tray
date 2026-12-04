using System.Text.RegularExpressions;

namespace AgentsTray.Domain;

/// <summary>Identifiers that end up in file names and command lines, so they are checked strictly.</summary>
public static partial class Ids
{
    public static bool IsSessionId(string? value)
    {
        return value is not null && SessionIdPattern().IsMatch(value);
    }

    public static bool IsAccountId(string? value)
    {
        return value is not null && AccountIdPattern().IsMatch(value);
    }

    [GeneratedRegex(@"\A[A-Za-z0-9-]{1,64}\z")]
    private static partial Regex SessionIdPattern();

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,39}\z")]
    private static partial Regex AccountIdPattern();
}