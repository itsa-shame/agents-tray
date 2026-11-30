namespace AgentsTray.Core.Presentation;

/// <summary>Where one of the app's own menus goes inside its page, and how tall its list may be (the rest scrolls).</summary>
/// <param name="ListHeight">The height the list gets inside the frame; less than its content when the menu scrolls.</param>
public readonly record struct MenuFrame(double Left, double Top, double Width, double Height, double ListHeight)
{
    public bool Scrolls(double contentHeight)
    {
        return ListHeight < contentHeight;
    }
}

/// <summary>
///     The app draws its menus itself, the same on every system (native ones fit neither the card nor its style), so it
///     places them the way native menus are placed: the top-left corner at the pointer; to the pointer's left when there
///     is
///     no room to its right; above the pointer when there is no room below; and, too tall for either, moved up until it
///     fits, as tall as the page allows, its list scrolling. Always at least <c>edge</c> inside the page.
/// </summary>
public static class MenuPlacement
{
    /// <param name="hostWidth">The page's width.</param>
    /// <param name="hostHeight">The page's height.</param>
    /// <param name="pointerX">The pointer, in page coordinates.</param>
    /// <param name="pointerY">The pointer, in page coordinates.</param>
    /// <param name="contentWidth">The widest entry, without the menu's own padding and border.</param>
    /// <param name="contentHeight">All entries' heights together.</param>
    /// <param name="chrome">The padding and border around the list, on both sides together.</param>
    /// <param name="edge">The least distance from the page's edges.</param>
    public static MenuFrame Place(double hostWidth, double hostHeight, double pointerX, double pointerY,
        double contentWidth, double contentHeight,
        double chrome, double edge)
    {
        var maxWidth = Math.Max(0, hostWidth - 2 * edge);
        var maxHeight = Math.Max(0, hostHeight - 2 * edge);
        var width = Math.Min(contentWidth + chrome, maxWidth);
        var height = Math.Min(contentHeight + chrome, maxHeight);
        var x = Math.Clamp(pointerX, edge, Math.Max(edge, hostWidth - edge));
        var y = Math.Clamp(pointerY, edge, Math.Max(edge, hostHeight - edge));

        var left = x + width <= hostWidth - edge ? x
            : x - width >= edge ? x - width
            : Math.Max(edge, hostWidth - edge - width);
        var top = y + height <= hostHeight - edge ? y
            : y - height >= edge ? y - height
            : Math.Max(edge, hostHeight - edge - height);
        return new MenuFrame(left, top, width, height, Math.Max(0, height - chrome));
    }
}