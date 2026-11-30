using System.Runtime.CompilerServices;
using AgentsTray.App.Linux.Interop;
using AgentsTray.Core.Design;
using Gtk;
using Microsoft.Extensions.Logging;
using Constants = Gdk.Constants;
using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Panels;

/// <summary>
///     The panel windows (history, settings): windows of their own, which GNOME centres on the screen when they open (the
///     card's surface layout does not reach them, <see cref="PanelSurfaceLayout" /> does). A frame like GNOME's own apps
///     (<see cref="PanelFrameStyle" />: title, window buttons, rounded corners) whose Esc asks to close the window.
/// </summary>
internal sealed class PanelWindows(ILoggerFactory loggers)
{
    private readonly ConditionalWeakTable<Window, object> _escapeHooked = [];
    private readonly PanelFrameStyle _frame = new();
    private readonly PanelSurfaceLayout _layout = new(loggers.CreateLogger<PanelSurfaceLayout>());

    /// <summary>Esc in a panel window; the argument is that window.</summary>
    public event EventHandler<Microsoft.Maui.Controls.Window>? Dismissed;

    /// <summary>
    ///     The size goes on the MAUI window before it is opened: the backend maps it to the GTK default size before it shows
    ///     the window, so the compositor places the window (GNOME: centred) at that size. The size is also the minimum, as
    ///     on macOS.
    /// </summary>
    public void Prepare(Microsoft.Maui.Controls.Window window, Size size)
    {
        window.Width = size.Width;
        window.Height = size.Height;
        window.MinimumWidth = size.Width;
        window.MinimumHeight = size.Height;
    }

    /// <summary>
    ///     The frame (<see cref="PanelFrameStyle" />) and Esc; the content is laid out again after changes inside it
    ///     (<see cref="PanelSurfaceLayout" />).
    /// </summary>
    public void Style(Microsoft.Maui.Controls.Window window, ThemeColors colors)
    {
        _layout.Watch(window);
        if (window.Native() is not { } native) return;

        native.SetDecorated(true);
        native.SetResizable(true);
        native.SetTitle(window.Title ?? "");
        _frame.Apply(native, colors);
        if (_escapeHooked.TryGetValue(native, out _)) return;

        var keys = EventControllerKey.New();
        keys.OnKeyPressed += (_, e) =>
        {
            if (e.Keyval != Constants.KEY_Escape) return false;

            Dismissed?.Invoke(this, window);
            return true;
        };
        native.AddController(keys);
        _escapeHooked.Add(native, keys);
    }

    /// <summary>Brings the window forward; Wayland gives no way to move it, the compositor placed it when it opened.</summary>
    public void Show(Microsoft.Maui.Controls.Window window)
    {
        window.Native()?.Present();
    }
}
