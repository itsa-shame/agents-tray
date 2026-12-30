using AgentsToolkit.UI.Design;
using Microsoft.Maui.Controls.Shapes;
using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace AgentsToolkit.UI.Common.Controls;

/// <summary>The robot mark in the card header.</summary>
public sealed class MarkView : ContentView
{
    public MarkView()
    {
        var mark = new ShapePath
            { Data = Icons.Mark(16), Aspect = Icons.FillAspect, WidthRequest = 16, HeightRequest = 16 };
        mark.SetDynamicResource(Shape.FillProperty, "AccentTextBrush");
        WidthRequest = 16;
        HeightRequest = 16;
        InputTransparent = true;
        Content = mark;
    }
}