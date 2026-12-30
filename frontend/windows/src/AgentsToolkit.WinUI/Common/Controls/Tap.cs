using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>
///     What a click on an element that is not a button does (a tile, a session row, a tab):
///     <c>controls:Tap.Command</c> with <c>Tap.Parameter</c> for the primary button, <c>Tap.RightCommand</c> with
///     <c>Tap.RightParameter</c> for the secondary one. The test engine runs the same commands, since WinUI cannot raise a
///     Tapped event from code.
/// </summary>
public static class Tap
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command", typeof(ICommand), typeof(Tap), new PropertyMetadata(null, OnCommandChanged));

    public static readonly DependencyProperty ParameterProperty = DependencyProperty.RegisterAttached(
        "Parameter", typeof(object), typeof(Tap), new PropertyMetadata(null));

    public static readonly DependencyProperty RightCommandProperty = DependencyProperty.RegisterAttached(
        "RightCommand", typeof(ICommand), typeof(Tap), new PropertyMetadata(null, OnCommandChanged));

    public static readonly DependencyProperty RightParameterProperty = DependencyProperty.RegisterAttached(
        "RightParameter", typeof(object), typeof(Tap), new PropertyMetadata(null));

    private static readonly DependencyProperty HookedProperty = DependencyProperty.RegisterAttached(
        "Hooked", typeof(bool), typeof(Tap), new PropertyMetadata(false));

    public static ICommand? GetCommand(DependencyObject element)
    {
        return (ICommand?)element.GetValue(CommandProperty);
    }

    public static void SetCommand(DependencyObject element, ICommand? value)
    {
        element.SetValue(CommandProperty, value);
    }

    public static object? GetParameter(DependencyObject element)
    {
        return element.GetValue(ParameterProperty);
    }

    public static void SetParameter(DependencyObject element, object? value)
    {
        element.SetValue(ParameterProperty, value);
    }

    public static ICommand? GetRightCommand(DependencyObject element)
    {
        return (ICommand?)element.GetValue(RightCommandProperty);
    }

    public static void SetRightCommand(DependencyObject element, ICommand? value)
    {
        element.SetValue(RightCommandProperty, value);
    }

    public static object? GetRightParameter(DependencyObject element)
    {
        return element.GetValue(RightParameterProperty);
    }

    public static void SetRightParameter(DependencyObject element, object? value)
    {
        element.SetValue(RightParameterProperty, value);
    }

    /// <summary>Runs the element's primary (or secondary) command, as a click does; false when it has none that can run.</summary>
    public static bool Invoke(DependencyObject element, bool secondary = false)
    {
        var command = secondary ? GetRightCommand(element) : GetCommand(element);
        var parameter = secondary ? GetRightParameter(element) : GetParameter(element);
        if (command?.CanExecute(parameter) != true) return false;

        command.Execute(parameter);
        return true;
    }

    private static void OnCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not UIElement target || (bool)element.GetValue(HookedProperty)) return;

        element.SetValue(HookedProperty, true);
        target.Tapped += (_, args) =>
        {
            if (Invoke(target)) args.Handled = true;
        };
        target.RightTapped += (_, args) =>
        {
            if (Invoke(target, true)) args.Handled = true;
        };
    }
}

/// <summary>
///     Enter in a text box runs <c>controls:Submit.Command</c> (a rename, a token): the test engine's <c>fill</c> with
///     <c>submit</c> runs the same command.
/// </summary>
public static class Submit
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command", typeof(ICommand), typeof(Submit), new PropertyMetadata(null, OnCommandChanged));

    public static ICommand? GetCommand(DependencyObject element)
    {
        return (ICommand?)element.GetValue(CommandProperty);
    }

    public static void SetCommand(DependencyObject element, ICommand? value)
    {
        element.SetValue(CommandProperty, value);
    }

    /// <summary>Runs the submit command; false when there is none or it cannot run.</summary>
    public static bool Invoke(DependencyObject element)
    {
        var command = GetCommand(element);
        if (command?.CanExecute(null) != true) return false;

        command.Execute(null);
        return true;
    }

    private static void OnCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not UIElement target || e.OldValue is not null) return;

        target.KeyDown += (_, args) =>
        {
            if (args.Key == Windows.System.VirtualKey.Enter && Invoke(target)) args.Handled = true;
        };
    }
}
