namespace AgentsTray.UI.Controls;

/// <summary>
/// Puts an element into the "PointerOver" visual state while the pointer is over it and back to
/// "Normal" when it leaves; the element's visual states (with TargetName setters) do the rest.
/// </summary>
public sealed class HoverBehavior : Behavior<VisualElement>
{
    public const string PointerOver = "PointerOver";
    public const string Normal = "Normal";

    private readonly PointerGestureRecognizer _pointer = new();

    protected override void OnAttachedTo(VisualElement element)
    {
        base.OnAttachedTo(element);
        _pointer.PointerEntered += (_, _) => VisualStateManager.GoToState(element, PointerOver);
        _pointer.PointerExited += (_, _) => VisualStateManager.GoToState(element, Normal);
        if (element is View view)
        {
            view.GestureRecognizers.Add(_pointer);
        }
    }

    protected override void OnDetachingFrom(VisualElement element)
    {
        if (element is View view)
        {
            view.GestureRecognizers.Remove(_pointer);
        }

        base.OnDetachingFrom(element);
    }
}
