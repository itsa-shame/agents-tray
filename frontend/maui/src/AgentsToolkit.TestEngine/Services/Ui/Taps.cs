using System.Reflection;
using AgentsToolkit.TestEngine.Services.Models;

namespace AgentsToolkit.TestEngine.Services.Ui;

/// <summary>
///     Taps a control the way a click does: through its own <see cref="TapGestureRecognizer" /> — the control's, or,
///     for a composite control such as CardButton, the first one inside it on a part that has no id of its own — so the
///     recognizer runs its command and raises Tapped exactly as for a real click. MAUI keeps
///     <c>TapGestureRecognizer.SendTapped</c> internal; it is called by reflection, and a MAUI update that changes it
///     fails here with a clear message. A MAUI <see cref="Button" /> is clicked through
///     <see cref="IButtonController" />. UI thread only.
/// </summary>
public static class Taps
{
    private static readonly MethodInfo? SendTapped = typeof(TapGestureRecognizer).GetMethod("SendTapped",
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, [typeof(View), typeof(Func<IElement?, Point?>)]);

    public static void Tap(IVisualTreeElement element, ButtonsMask button, int taps)
    {
        if (element is Button mauiButton && button == ButtonsMask.Primary && taps == 1)
        {
            ((IButtonController)mauiButton).SendClicked();
            return;
        }

        var (owner, recognizer) = FindRecognizer(element, button, taps)
                                  ?? throw new EngineException(RpcErrorCodes.NotActionable,
                                      $"{VisualTree.PathOf(element)} ({element.GetType().Name}) takes no " +
                                      $"{Describe(button, taps)}.");
        if (SendTapped is null)
            throw new EngineException(RpcErrorCodes.InternalError,
                "TapGestureRecognizer.SendTapped(View, Func<IElement, Point?>) is gone from this MAUI version; " +
                "update Taps for it.");

        SendTapped.Invoke(recognizer, [owner, null]);
    }

    /// <summary>Whether the control takes a tap of this kind (for the journal and the waits).</summary>
    public static bool Takes(IVisualTreeElement element, ButtonsMask button, int taps)
    {
        return element is Button || FindRecognizer(element, button, taps) is not null;
    }

    private static (View Owner, TapGestureRecognizer Recognizer)? FindRecognizer(IVisualTreeElement element,
        ButtonsMask button, int taps)
    {
        if (Own(element, button, taps) is { } own) return own;

        var stack = new Stack<IVisualTreeElement>(VisualTree.Children(element).Reverse());
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            // A part with an id of its own is another control (a button inside a row), never the row's tap.
            if (current is Element { AutomationId.Length: > 0 }) continue;
            if (Own(current, button, taps) is { } found) return found;

            foreach (var child in VisualTree.Children(current).Reverse()) stack.Push(child);
        }

        return null;
    }

    private static (View, TapGestureRecognizer)? Own(IVisualTreeElement element, ButtonsMask button, int taps)
    {
        if (element is not View view) return null;

        var recognizer = view.GestureRecognizers.OfType<TapGestureRecognizer>()
            .FirstOrDefault(tap => (tap.Buttons & button) != 0 && tap.NumberOfTapsRequired == taps);
        return recognizer is null ? null : (view, recognizer);
    }

    private static string Describe(ButtonsMask button, int taps)
    {
        var kind = button == ButtonsMask.Secondary ? "secondary click" : "click";
        return taps == 1 ? kind : $"{taps}-tap {kind}";
    }
}
