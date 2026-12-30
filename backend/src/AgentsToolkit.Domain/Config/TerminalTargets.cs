namespace AgentsToolkit.Domain.Config;

/// <summary>The stored codes of <see cref="TerminalTarget" />: <c>newWindow</c>, <c>newTab</c>.</summary>
public static class TerminalTargets
{
    public static string Code(TerminalTarget terminal)
    {
        return terminal == TerminalTarget.NewTab ? "newTab" : "newWindow";
    }

    /// <summary>Case aside; null for a code it does not know.</summary>
    public static TerminalTarget? Parse(string? code)
    {
        return code?.Trim().ToLowerInvariant() switch
        {
            "newwindow" => TerminalTarget.NewWindow,
            "newtab" => TerminalTarget.NewTab,
            _ => null
        };
    }
}
