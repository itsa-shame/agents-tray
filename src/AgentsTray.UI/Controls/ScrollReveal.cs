namespace AgentsTray.UI.Controls;

/// <summary>
/// Scrolls a <see cref="ScrollView"/> so that a view that has just appeared in it (a form opened under a
/// table) is in sight as a whole: its bottom at the bottom of the viewport, or its top at the top when it is
/// taller than the viewport. It waits for the layout that shows the view (the content's size changes),
/// with a short fallback for when nothing changes size.
/// </summary>
public sealed class ScrollReveal
{
    private static readonly TimeSpan Fallback = TimeSpan.FromMilliseconds(150);

    private readonly ScrollView _scroll;
    private View? _pending;

    public ScrollReveal(ScrollView scroll)
    {
        _scroll = scroll;
        if (scroll.Content is { } content)
        {
            content.SizeChanged += (_, _) => TryReveal();
        }
    }

    /// <summary>Brings <paramref name="target"/> into sight once it is laid out.</summary>
    public void Reveal(View target)
    {
        _pending = target;
        _scroll.Dispatcher.DispatchDelayed(Fallback, TryReveal);
    }

    private void TryReveal()
    {
        if (_pending is not { IsVisible: true, Height: > 0 } target)
        {
            return;
        }

        _pending = null;
        var position = target.Height > _scroll.Height ? ScrollToPosition.Start : ScrollToPosition.End;

        // The next turn of the loop: the native scroller learns the new content size after this layout pass.
        _scroll.Dispatcher.Dispatch(() => _ = _scroll.ScrollToAsync(target, position, animated: true));
    }
}
