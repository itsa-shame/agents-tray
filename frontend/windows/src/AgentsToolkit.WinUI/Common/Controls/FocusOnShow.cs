using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     <c>controls:FocusOnShow.Enabled="True"</c> on a text box: the caret goes into it whenever it comes into view (a
///     rename's box, a new subscription's name), so typing starts right away. A collapsed element has no size; the first
///     size it gets is the moment it appears.
/// </summary>
public static class FocusOnShow
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(FocusOnShow), new PropertyMetadata(false, OnEnabledChanged));

    public static bool GetEnabled(DependencyObject element)
    {
        return (bool)element.GetValue(EnabledProperty);
    }

    public static void SetEnabled(DependencyObject element, bool value)
    {
        element.SetValue(EnabledProperty, value);
    }

    private static void OnEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not Control control || e.NewValue is not true) return;

        control.SizeChanged += (_, args) =>
        {
            if (args.PreviousSize.Height <= 0 && args.NewSize.Height > 0)
                control.DispatcherQueue.TryEnqueue(() => control.Focus(FocusState.Programmatic));
        };
    }
}
