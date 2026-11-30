using Microsoft.Maui.Layouts;
using GtkBorderHandler = Microsoft.Maui.Platforms.Linux.Gtk4.Handlers.BorderHandler;

namespace AgentsTray.App.Linux.Handlers;

/// <summary>
///     The GTK4 backend's Border handler returns its content's measure as the Border's size, so WidthRequest,
///     HeightRequest and the minimum/maximum sizes never apply: the card's 32 px buttons shrank to their text
///     and the 76 px tiles to their rings. MAUI's own handlers resolve those constraints after measuring (as the
///     backend's ContentView handler does too); this one does the same.
/// </summary>
internal sealed class SizedBorderHandler : GtkBorderHandler
{
    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
    {
        var measured = base.GetDesiredSize(widthConstraint, heightConstraint);
        if (VirtualView is not { } view) return measured;

        return new Size(
            LayoutManager.ResolveConstraints(widthConstraint, view.Width, measured.Width, view.MinimumWidth,
                view.MaximumWidth),
            LayoutManager.ResolveConstraints(heightConstraint, view.Height, measured.Height, view.MinimumHeight,
                view.MaximumHeight));
    }
}