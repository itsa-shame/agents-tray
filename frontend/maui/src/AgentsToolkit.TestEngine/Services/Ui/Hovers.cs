using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.UI.Common.Controls;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     The pointer over a control, or away from it: what <see cref="HoverBehavior" />'s pointer events do, done to the
///     nearest element at or above the control that has the behaviour (a session row shows its actions while hovered).
///     UI thread only.
/// </summary>
public static class Hovers
{
    public static void Hover(IVisualTreeElement element, bool leave)
    {
        var hovered = HoverTarget(element) ?? throw new EngineException(RpcErrorCodes.NotActionable,
            $"Cannot hover {VisualTree.PathOf(element)}: neither it nor a parent reacts to the pointer.");
        VisualStateManager.GoToState(hovered, leave ? HoverBehavior.Normal : HoverBehavior.PointerOver);
    }

    private static VisualElement? HoverTarget(IVisualTreeElement element)
    {
        for (var current = element; current is not null; current = current.GetVisualParent())
            if (current is VisualElement visual && visual.Behaviors.OfType<HoverBehavior>().Any())
                return visual;

        return null;
    }
}
