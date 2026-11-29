namespace AgentsTray.App.Linux.Handlers;

/// <summary>
/// Sizes the card's GTK window through the card's surface (the page's content) and keeps that surface laid
/// out, around two gaps of the GTK4 backend: its page handler never measures the page's content, and a page
/// places a content with an explicit size at whatever size that content was last measured at (the card came
/// out 0×0 or as wide as its text); and a change inside the card that does not resize it (a settings page
/// switched, a section shown) was laid out with stale sizes (labels wrapped a word per line). So the surface
/// is measured and arranged here after each resize, and again after any change inside it.
/// </summary>
internal sealed class CardSurfaceLayout
{
    private View? _surface;
    private bool _queued;
    private bool _running;

    /// <summary>A non-resizable GTK window takes its content's size, so the surface is given the card's size.</summary>
    public void Resize(Window window, Size size)
    {
        if (window.Page is not ContentPage { Content: View surface })
        {
            return;
        }

        Watch(surface);
        surface.WidthRequest = size.Width;
        surface.HeightRequest = size.Height;
        Relayout(surface);
    }

    private void Watch(View surface)
    {
        if (ReferenceEquals(surface, _surface))
        {
            return;
        }

        _surface = surface;
        AddedChildLayout.Watch(surface);
        surface.MeasureInvalidated += (_, _) =>
        {
            if (_running || _queued)
            {
                return;
            }

            _queued = true;
            surface.Dispatcher.Dispatch(() =>
            {
                _queued = false;
                Relayout(surface);
            });
        };
    }

    private void Relayout(View surface)
    {
        if (surface.WidthRequest <= 0 || surface.HeightRequest <= 0)
        {
            return;
        }

        _running = true;
        try
        {
            var bounds = new Rect(0, 0, surface.WidthRequest, surface.HeightRequest);
            ((IView)surface).Measure(bounds.Width, bounds.Height);
            ((IView)surface).Arrange(bounds);
        }
        finally
        {
            _running = false;
        }
    }
}
