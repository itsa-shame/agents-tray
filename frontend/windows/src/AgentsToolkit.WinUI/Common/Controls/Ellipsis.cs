using AgentsToolkit.WinUI.Common.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     A middle ellipsis for a TextBlock that shows a path (<c>controls:Ellipsis.Middle="True"</c>): WinUI only trims at the
///     end, which loses the folder's name (KNOWN-ISSUES W1). The whole text is shown; only when WinUI reports it trimmed
///     (the width it was given is too small) is it fitted with <see cref="MiddleEllipsis" />, measured in its own font, and
///     the whole text comes back when the TextBlock grows. The whole text stays readable through
///     <see cref="GetFullText" /> (the test engine reads it, as the MAUI label kept it).
/// </summary>
public static class Ellipsis
{
    public static readonly DependencyProperty MiddleProperty = DependencyProperty.RegisterAttached(
        "Middle", typeof(bool), typeof(Ellipsis), new PropertyMetadata(false, OnMiddleChanged));

    private static readonly DependencyProperty FullTextProperty = DependencyProperty.RegisterAttached(
        "FullText", typeof(string), typeof(Ellipsis), new PropertyMetadata(null));

    private static readonly DependencyProperty FittingProperty = DependencyProperty.RegisterAttached(
        "Fitting", typeof(bool), typeof(Ellipsis), new PropertyMetadata(false));

    public static bool GetMiddle(DependencyObject element)
    {
        return (bool)element.GetValue(MiddleProperty);
    }

    public static void SetMiddle(DependencyObject element, bool value)
    {
        element.SetValue(MiddleProperty, value);
    }

    /// <summary>The whole text of a fitted TextBlock; null for any other element.</summary>
    public static string? GetFullText(DependencyObject element)
    {
        return element.GetValue(FullTextProperty) as string;
    }

    private static void OnMiddleChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not TextBlock text || e.NewValue is not true) return;

        text.TextTrimming = TextTrimming.CharacterEllipsis;
        text.SetValue(FullTextProperty, text.Text);
        text.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) =>
        {
            if (!(bool)text.GetValue(FittingProperty)) text.SetValue(FullTextProperty, text.Text);
        });
        text.IsTextTrimmedChanged += (_, _) =>
        {
            if (text.IsTextTrimmed) Fit(text);
        };
        text.SizeChanged += (_, args) =>
        {
            // Room again: the whole text, fitted anew if WinUI still has to trim it.
            if (args.NewSize.Width > args.PreviousSize.Width + 0.5) Show(text, GetFullText(text) ?? "");
        };
    }

    private static void Fit(TextBlock text)
    {
        var width = text.ActualWidth;
        if (width <= 0 || GetFullText(text) is not { Length: > 0 } full) return;

        var probe = new TextBlock
        {
            FontFamily = text.FontFamily, FontSize = text.FontSize, FontWeight = text.FontWeight,
            FontStyle = text.FontStyle, TextWrapping = TextWrapping.NoWrap
        };
        Show(text, MiddleEllipsis.Fit(full, width, candidate =>
        {
            probe.Text = candidate;
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return probe.DesiredSize.Width;
        }));
    }

    private static void Show(TextBlock text, string value)
    {
        if (value == text.Text) return;

        text.SetValue(FittingProperty, true);
        text.Text = value;
        text.SetValue(FittingProperty, false);
    }
}
