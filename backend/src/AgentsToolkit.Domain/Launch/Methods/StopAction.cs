namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>
///     What Stop closes besides ending the agent: its tab (the default), or the whole window that holds it — an IDE's
///     window (the IDE's plugin closes it), Windows Terminal's window with every tab in it (the terminal asks first when
///     others are open). Elsewhere each agent has a window of its own, which closes either way.
/// </summary>
public enum StopAction
{
    CloseTab,
    CloseWindow
}

/// <summary>The stored codes of <see cref="StopAction" />: <c>closeTab</c>, <c>closeWindow</c>.</summary>
public static class StopActions
{
    public static string Code(StopAction action)
    {
        return action == StopAction.CloseWindow ? "closeWindow" : "closeTab";
    }

    /// <summary>Case aside; null for a code it does not know.</summary>
    public static StopAction? Parse(string? code)
    {
        return code?.Trim().ToLowerInvariant() switch
        {
            "closetab" => StopAction.CloseTab,
            "closewindow" => StopAction.CloseWindow,
            _ => null
        };
    }
}
