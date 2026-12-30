namespace AgentsToolkit.WinUI.TestEngine.Services.Ui.Models;

/// <summary>
///     A locator: the AutomationId path to a control, each id looked up inside the control the previous one found
///     (<c>["subscription:work", "rename"]</c>), in one window (<c>card</c>, <c>history</c>, <c>settings</c>) or in
///     any.
/// </summary>
public sealed record UiTarget(string? Window, IReadOnlyList<string> Path)
{
    public static UiTarget Of(string id, string? window = null)
    {
        return new UiTarget(window, [id]);
    }

    public override string ToString()
    {
        return (Window is null ? "" : Window + ": ") + string.Join(" > ", Path);
    }
}
