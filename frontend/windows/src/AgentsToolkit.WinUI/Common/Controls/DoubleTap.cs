using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     What a double click on an element does (a subscription's name renames it, a shortcut's row records its keys):
///     <c>controls:DoubleTap.Action</c> with <c>DoubleTap.Argument</c>, like <see cref="Tap" />, so the test engine can run
///     the same command. Not named Command / Parameter: the XAML compiler makes clashing fields for two attached
///     properties of one name on one element.
/// </summary>
public static class DoubleTap
{
    public static readonly DependencyProperty ActionProperty = DependencyProperty.RegisterAttached(
        "Action", typeof(ICommand), typeof(DoubleTap), new PropertyMetadata(null, OnCommandChanged));

    public static readonly DependencyProperty ArgumentProperty = DependencyProperty.RegisterAttached(
        "Argument", typeof(object), typeof(DoubleTap), new PropertyMetadata(null));

    public static ICommand? GetAction(DependencyObject element)
    {
        return (ICommand?)element.GetValue(ActionProperty);
    }

    public static void SetAction(DependencyObject element, ICommand? value)
    {
        element.SetValue(ActionProperty, value);
    }

    public static object? GetArgument(DependencyObject element)
    {
        return element.GetValue(ArgumentProperty);
    }

    public static void SetArgument(DependencyObject element, object? value)
    {
        element.SetValue(ArgumentProperty, value);
    }

    /// <summary>Runs the element's double-click command, as a double click does; false when it has none that can run.</summary>
    public static bool Invoke(DependencyObject element)
    {
        var command = GetAction(element);
        var parameter = GetArgument(element);
        if (command?.CanExecute(parameter) != true) return false;

        command.Execute(parameter);
        return true;
    }

    private static void OnCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not UIElement target || e.OldValue is not null) return;

        target.DoubleTapped += (_, args) =>
        {
            if (Invoke(target)) args.Handled = true;
        };
    }
}
