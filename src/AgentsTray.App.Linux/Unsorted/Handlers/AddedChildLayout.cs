using Gtk;
using Microsoft.Maui.Platforms.Linux.Gtk4.Platform;

namespace AgentsTray.App.Linux.Handlers;

/// <summary>
///     Gap of the GTK4 backend (maui-labs 0.1.0-preview.14): a view added below a surface that was laid out already kept
///     GTK's
///     first placement until something else moved it. A variable row added on Agents › Configurations was drawn over the
///     first
///     row with the space under it empty, and a menu's last row stayed blank until the pointer passed over it
///     (KNOWN-ISSUES
///     L10). For every view added below a watched surface (the card, a panel window), the view and its parent ask GTK for
///     a
///     new allocation and a redraw on the next turn of the UI loop, when MAUI has arranged them, and once more a moment
///     later, so GTK places the view where MAUI put it. MAUI arranged the view before it was the panel's child, so the
///     backend's
///     panel never got its bounds and GTK allocated it 1×1 (measured): the panel gets the view's frame again
///     (`GtkLayoutPanel.ArrangeChild`). It follows MAUI's DescendantAdded: entries appended to the layout handler's
///     command
///     mapper never ran (the backend does not add children through it).
/// </summary>
internal static class AddedChildLayout
{
    private static readonly TimeSpan SecondPass = TimeSpan.FromMilliseconds(100);

    public static void Watch(Element root)
    {
        root.DescendantAdded += (_, e) => Refresh(e.Element);
    }

    private static void Refresh(Element element)
    {
        if (element is not VisualElement view) return;

        void Queue()
        {
            var own = view.Handler?.PlatformView as Widget;
            var parent = (view.Parent as VisualElement)?.Handler?.PlatformView as Widget;
            // MAUI arranged the view before it was the panel's child, so the panel never got its bounds and GTK gave it
            // 1×1 (logged): hand the panel the view's frame again.
            if (parent is GtkLayoutPanel panel && own is not null && view.Frame is { Width: > 0, Height: > 0 } frame)
                panel.ArrangeChild(own, frame);

            foreach (var widget in new[] { own, parent })
            {
                widget?.QueueAllocate();
                widget?.QueueDraw();
            }
        }

        view.Dispatcher.Dispatch(Queue);
        view.Dispatcher.DispatchDelayed(SecondPass, Queue);
    }
}