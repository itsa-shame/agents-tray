namespace AgentsToolkit.UI.Common.Controls;

/// <summary>Where an element sits inside one of its ancestors, scroll offsets included.</summary>
public static class ViewGeometry
{
    public static Point PositionIn(VisualElement element, VisualElement ancestor)
    {
        double x = 0, y = 0;
        Element? current = element;
        while (current is not null && !ReferenceEquals(current, ancestor))
        {
            if (current is VisualElement visual)
            {
                x += visual.X + visual.TranslationX;
                y += visual.Y + visual.TranslationY;
            }

            current = current.Parent;
            if (current is ScrollView scroll)
            {
                x -= scroll.ScrollX;
                y -= scroll.ScrollY;
            }
        }

        return new Point(x, y);
    }
}