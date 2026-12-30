using AgentsToolkit.WinUI.Design;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>The robot mark in the card's title strip, in the accent text colour.</summary>
public sealed partial class MarkView : Grid
{
    private const double MarkSize = 16;

    public MarkView()
    {
        Width = Height = MarkSize;
        IsHitTestVisible = false;
        Children.Add(new Path
        {
            Data = Icons.Mark(),
            Stretch = Stretch.Uniform,
            Width = MarkSize,
            Height = MarkSize,
            Fill = ThemeResources.Brush("AccentTextBrush")
        });
    }
}
