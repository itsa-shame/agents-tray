using AgentsTray.Core.Text;
using Microsoft.Maui.Handlers;
using WinSize = Windows.Foundation.Size;
using WinTextBlock = Microsoft.UI.Xaml.Controls.TextBlock;

namespace AgentsTray.App.WinUI;

/// <summary>
/// WinUI's TextBlock trims only at the end, so a label set to <see cref="LineBreakMode.MiddleTruncation"/> showed
/// "C:\Users\user\projects…" and never the folder's own name (the launch line, the folder menu, the settings' paths).
/// For such a label the TextBlock's text is fitted to its arranged width with "…" in the middle
/// (<see cref="MiddleEllipsis.Fit"/>, measured by a TextBlock in the same font) whenever its text, font or width changes;
/// the label's own Text, and with it its bindings and tips, stays whole. Text and font changes are followed on the
/// TextBlock itself: mapper entries for them were dropped when MAUI Controls replaced its own Text mapping, so a label
/// whose text changed later (the launch line after a folder was pinned) kept WinUI's end ellipsis.
/// </summary>
internal static class MiddleEllipsisLabels
{
    private const string AttachKey = "AgentsTrayMiddleEllipsis";
    private const double Tolerance = 0.5;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Label, string> Attached = new();
    private static WinTextBlock? s_measurer;

    /// <summary>Hooks every label handler; call once before the app is built.</summary>
    public static void Register()
    {
        LabelHandler.Mapper.AppendToMapping(AttachKey, (handler, _) => Attach(handler));
    }

    private static void Attach(ILabelHandler handler)
    {
        if (handler.VirtualView is not Label label || Attached.TryGetValue(label, out _))
        {
            return;
        }

        Attached.Add(label, AttachKey);
        label.SizeChanged += (_, _) => Refit(handler);
        label.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Label.LineBreakMode))
            {
                Refit(handler);
            }
        };
        if (handler.PlatformView is WinTextBlock block)
        {
            // A fitted text set here comes back through the Text callback once, finds itself fitted and stops.
            foreach (var property in new[] { WinTextBlock.TextProperty, WinTextBlock.FontSizeProperty, WinTextBlock.FontFamilyProperty, WinTextBlock.FontWeightProperty })
            {
                block.RegisterPropertyChangedCallback(property, (_, _) => Refit(handler));
            }
        }

        Refit(handler);
    }

    /// <summary>
    /// Fits the TextBlock's text to the width MAUI gave the label. Not the TextBlock's ActualWidth: that is the width of
    /// its current text, so each fit made the next one narrower.
    /// </summary>
    private static void Refit(ILabelHandler handler)
    {
        if (handler.PlatformView is not WinTextBlock block
            || handler.VirtualView is not Label { LineBreakMode: LineBreakMode.MiddleTruncation, FormattedText: null } label)
        {
            return;
        }

        var width = label.Width - label.Padding.HorizontalThickness;
        if (width <= 0)
        {
            return;
        }

        var fitted = MiddleEllipsis.Fit(label.Text ?? "", width + Tolerance, text => Measure(block, text));
        if (block.Text != fitted)
        {
            block.Text = fitted;
        }
    }

    /// <summary>The width <paramref name="text"/> takes in <paramref name="block"/>'s font, on one line.</summary>
    private static double Measure(WinTextBlock block, string text)
    {
        var measurer = s_measurer ??= new WinTextBlock { TextWrapping = Microsoft.UI.Xaml.TextWrapping.NoWrap };
        measurer.FontFamily = block.FontFamily;
        measurer.FontSize = block.FontSize;
        measurer.FontWeight = block.FontWeight;
        measurer.FontStyle = block.FontStyle;
        measurer.FontStretch = block.FontStretch;
        measurer.CharacterSpacing = block.CharacterSpacing;
        measurer.Text = text;
        measurer.Measure(new WinSize(double.PositiveInfinity, double.PositiveInfinity));
        return measurer.DesiredSize.Width;
    }
}
