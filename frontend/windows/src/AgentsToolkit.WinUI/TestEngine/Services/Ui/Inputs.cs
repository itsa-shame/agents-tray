using System.Globalization;
using System.Reflection;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.TestEngine.Services.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace AgentsToolkit.WinUI.TestEngine.Services.Ui;

/// <summary>
///     Typing, switching, choosing, hovering: a text field's text set as typing ends with it (its bindings run), Enter on
///     request (<see cref="Submit" />); a switch or check box set to a value; an option chosen in a select; a row's hover
///     state. UI thread only.
/// </summary>
public static class Inputs
{
    public static void Fill(DependencyObject element, string text, bool submit)
    {
        switch (element)
        {
            case TextBox { IsReadOnly: true }:
                throw new EngineException(RpcErrorCodes.NotActionable, $"{VisualTree.PathOf(element)} is read-only.");
            case TextBox box:
                box.Focus(FocusState.Programmatic);
                box.Text = text;
                break;
            case PasswordBox password:
                password.Focus(FocusState.Programmatic);
                password.Password = text;
                break;
            case AutoSuggestBox suggest:
                suggest.Text = text;
                break;
            default:
                throw new EngineException(RpcErrorCodes.NotActionable,
                    $"{VisualTree.PathOf(element)} ({element.GetType().Name}) is not a text field.");
        }

        if (submit && !Submit.Invoke(element))
            throw new EngineException(RpcErrorCodes.NotActionable, $"Enter does nothing in {VisualTree.PathOf(element)}.");
    }

    /// <summary>Sets the control's checked / toggled state; returns false when it already had it.</summary>
    public static bool Toggle(DependencyObject element, bool? value)
    {
        switch (element)
        {
            case ToggleSwitch toggle:
                return Set(value ?? !toggle.IsOn, toggle.IsOn, next => toggle.IsOn = next);
            case ToggleButton button:
                var current = button.IsChecked == true;
                return Set(value ?? !current, current, next => button.IsChecked = next);
        }

        // The app's own check rows show IsChecked one way and change it through their click.
        if (ElementProps.Read(element, "IsChecked") is not bool state)
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"{VisualTree.PathOf(element)} ({element.GetType().Name}) has no on/off state.");

        if ((value ?? !state) == state) return false;

        Taps.Tap(element, false, 1);
        return true;
    }

    /// <summary>
    ///     Chooses the option whose value reads <paramref name="value" />: the app's select through its own Choose (as the
    ///     user's click on the option does), a ComboBox through its selection.
    /// </summary>
    public static void Choose(DependencyObject element, string value)
    {
        if (element is ComboBox combo)
        {
            var item = combo.Items.FirstOrDefault(entry => Matches(entry, value))
                       ?? throw NoOption(element, value);
            combo.SelectedItem = item;
            return;
        }

        var choose = element.GetType().GetMethod("Choose", BindingFlags.Public | BindingFlags.Instance, [typeof(object)]);
        if (choose is null || ElementProps.Read(element, "Options") is not System.Collections.IEnumerable options)
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"{VisualTree.PathOf(element)} ({element.GetType().Name}) is not a select.");

        var option = options.Cast<object>().FirstOrDefault(entry => Matches(entry, value)) ?? throw NoOption(element, value);
        choose.Invoke(element, [ElementProps.Read(option, "Value")]);
    }

    /// <summary>The id of an option's row in an open select list (docs/testing/harness/ui-ids.md).</summary>
    public static string OptionId(string value)
    {
        return "select-option:" + value;
    }

    /// <summary>A ComboBox takes the option at once; the app's own select is clicked, which opens its list.</summary>
    public static void OpenSelect(DependencyObject element, string value)
    {
        if (element is ComboBox)
            Choose(element, value);
        else
            Taps.Tap(element, false, 1);
    }

    /// <summary>The pointer over the row (or away from it), as a mouse resting on it shows its buttons.</summary>
    public static void Hover(DependencyObject element, bool leave)
    {
        Common.Controls.Hover.Set(element, !leave);
    }

    private static bool Matches(object option, string value)
    {
        var raw = ElementProps.Read(option, "Value") ?? option;
        return string.Equals(Convert.ToString(raw, CultureInfo.InvariantCulture), value, StringComparison.Ordinal);
    }

    private static EngineException NoOption(DependencyObject element, string value)
    {
        return new EngineException(RpcErrorCodes.NotFound, $"{VisualTree.PathOf(element)} has no option '{value}'.");
    }

    private static bool Set(bool next, bool current, Action<bool> apply)
    {
        if (next == current) return false;

        apply(next);
        return true;
    }
}
