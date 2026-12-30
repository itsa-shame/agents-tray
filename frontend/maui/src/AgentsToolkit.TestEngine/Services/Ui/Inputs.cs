using AgentsToolkit.TestEngine.Services.Models;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     Typing and switching: a text field's text set as typing ends with it (its TextChanged and the bindings run), Enter
///     on request; a switch or check box set to a value; the app's own check rows tapped when their state differs. UI
///     thread only.
/// </summary>
public static class Inputs
{
    public static void Fill(IVisualTreeElement element, string text, bool submit)
    {
        if (element is not InputView input)
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"{VisualTree.PathOf(element)} ({element.GetType().Name}) is not a text field.");
        if (input.IsReadOnly)
            throw new EngineException(RpcErrorCodes.NotActionable, $"{VisualTree.PathOf(element)} is read-only.");

        input.Focus();
        input.Text = text;
        if (submit && input is Entry entry) ((IEntryController)entry).SendCompleted();
    }

    /// <summary>Sets the control's checked / toggled state; returns false when it already had it.</summary>
    public static bool Toggle(IVisualTreeElement element, bool? value)
    {
        switch (element)
        {
            case Switch toggle:
                return Set(value ?? !toggle.IsToggled, toggle.IsToggled, next => toggle.IsToggled = next);
            case CheckBox box:
                return Set(value ?? !box.IsChecked, box.IsChecked, next => box.IsChecked = next);
        }

        // The app's own check rows (RadioRow, CheckMark…) show IsChecked one way and change it through their tap.
        var property = element.GetType().GetProperty("IsChecked");
        if (property?.GetValue(element) is not bool current)
            throw new EngineException(RpcErrorCodes.NotActionable,
                $"{VisualTree.PathOf(element)} ({element.GetType().Name}) has no on/off state.");

        if ((value ?? !current) == current) return false;

        Taps.Tap(element, ButtonsMask.Primary, 1);
        return true;
    }

    private static bool Set(bool next, bool current, Action<bool> apply)
    {
        if (next == current) return false;

        apply(next);
        return true;
    }
}
