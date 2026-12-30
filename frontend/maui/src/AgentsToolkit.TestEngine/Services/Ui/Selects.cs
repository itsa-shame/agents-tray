using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.UI.Common.Controls;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     Choosing an option: a MAUI <see cref="Picker" /> takes the item whose text is the value; the app's own
///     <see cref="SelectBox" /> is opened with a tap, and its option row (<see cref="SelectOption.IdOf" />) is tapped
///     next. UI thread only.
/// </summary>
public static class Selects
{
    public static string OptionId(string value)
    {
        return SelectOption.IdOf(value);
    }

    /// <summary>Picks the value in a picker, or opens a select box's list (its option is then tapped by the caller).</summary>
    public static void Open(IVisualTreeElement element, string value)
    {
        switch (element)
        {
            case Picker picker:
                var index = picker.Items.IndexOf(value);
                if (index < 0)
                    throw new EngineException(RpcErrorCodes.NotFound,
                        $"{VisualTree.PathOf(element)} has no item '{value}': {string.Join(", ", picker.Items)}.");

                picker.SelectedIndex = index;
                return;
            case SelectBox box:
                if (!box.Options.Any(option => SelectOption.IdOf(option.Value) == OptionId(value)))
                    throw new EngineException(RpcErrorCodes.NotFound,
                        $"{VisualTree.PathOf(element)} has no option '{value}': " +
                        $"{string.Join(", ", box.Options.Select(option => $"{option.Value} ({option.Text})"))}.");

                if (!box.IsOpen) Taps.Tap(box, ButtonsMask.Primary, 1);
                return;
            default:
                throw new EngineException(RpcErrorCodes.NotActionable,
                    $"{VisualTree.PathOf(element)} ({element.GetType().Name}) has no options.");
        }
    }
}
