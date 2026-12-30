namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>The stored codes of <see cref="LineEndingChoice" />: <c>none</c>, <c>lf</c>, <c>crlf</c>.</summary>
public static class LineEndingChoices
{
    public static string Code(LineEndingChoice choice)
    {
        return choice switch
        {
            LineEndingChoice.Lf => "lf",
            LineEndingChoice.Crlf => "crlf",
            _ => "none"
        };
    }

    /// <summary>Case aside; null for a code it does not know.</summary>
    public static LineEndingChoice? Parse(string? code)
    {
        return code?.Trim().ToLowerInvariant() switch
        {
            "none" => LineEndingChoice.None,
            "lf" => LineEndingChoice.Lf,
            "crlf" => LineEndingChoice.Crlf,
            _ => null
        };
    }
}
