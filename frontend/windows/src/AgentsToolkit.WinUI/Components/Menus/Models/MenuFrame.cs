namespace AgentsToolkit.WinUI.Components.Menus.Models;

/// <summary>Where one of the app's own menus goes inside its page, and how tall its list may be (the rest scrolls).</summary>
/// <param name="ListHeight">The height the list gets inside the frame; less than its content when the menu scrolls.</param>
public readonly record struct MenuFrame(double Left, double Top, double Width, double Height, double ListHeight)
{
    public bool Scrolls(double contentHeight)
    {
        return ListHeight < contentHeight;
    }
}