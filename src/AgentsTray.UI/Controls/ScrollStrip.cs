namespace AgentsTray.UI.Controls;

/// <summary>
/// A horizontal scroll bar drawn by the app for a <see cref="ScrollView"/> (WinUI hides its own until the pointer comes
/// near, and the platforms differ): a track and a thumb <see cref="Thickness"/> thick, always shown while the content is
/// wider than the view and kept in the layout (unseen) otherwise, so nothing moves when it appears. The whole strip takes
/// the pointer, not just the bar: a drag anywhere on it moves the thumb with the pointer, a click on the track beside the
/// thumb scrolls a page toward the click, and the thumb darkens while the pointer is over the strip or dragging.
/// </summary>
public sealed class ScrollStrip : ContentView
{
    public static readonly BindableProperty ThicknessProperty = BindableProperty.Create(
        nameof(Thickness), typeof(double), typeof(ScrollStrip), 8.0,
        propertyChanged: (bindable, _, _) => ((ScrollStrip)bindable).ApplyThickness());

    private const double MinThumb = 32;
    private const string ThumbColor = "TextSecondaryColor";
    private const string ThumbActiveColor = "TextPrimaryColor";

    private readonly BoxView _track = new() { VerticalOptions = LayoutOptions.Center };
    private readonly BoxView _thumb = new() { VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Start };

    private ScrollView? _target;
    private double _dragStart;
    private bool _hovered;
    private bool _dragging;

    public ScrollStrip()
    {
        _track.SetDynamicResource(BoxView.ColorProperty, "TrackFillColor");
        var area = new Grid { Children = { _track, _thumb } };
        area.SetDynamicResource(BackgroundProperty, "HitFillBrush");

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPan;
        area.GestureRecognizers.Add(pan);
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTap;
        area.GestureRecognizers.Add(tap);
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => SetHovered(true);
        pointer.PointerExited += (_, _) => SetHovered(false);
        area.GestureRecognizers.Add(pointer);

        Content = area;
        ApplyThickness();
        ShowActive();
        SizeChanged += (_, _) => Update();
        Update();
    }

    /// <summary>The bar's thickness; the strip's own height (the part that takes the pointer) is set apart.</summary>
    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    /// <summary>Follows <paramref name="target"/>: its scrolling, its size and its content's size.</summary>
    public void Attach(ScrollView target)
    {
        _target = target;
        target.Scrolled += (_, _) => Update();
        target.SizeChanged += (_, _) => Update();
        target.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ScrollView.ContentSize))
            {
                Update();
            }
        };
        Update();
    }

    private double Viewport => _target?.Width ?? 0;

    private double Extent => _target?.ContentSize.Width ?? 0;

    private double MaxScroll => Math.Max(0, Extent - Viewport);

    private double ThumbWidth => Extent <= 0 ? Width : Math.Clamp(Width * Viewport / Extent, Math.Min(MinThumb, Width), Width);

    private void ApplyThickness()
    {
        foreach (var bar in new[] { _track, _thumb })
        {
            bar.HeightRequest = Thickness;
            bar.CornerRadius = Thickness / 2;
        }
    }

    private void SetHovered(bool hovered)
    {
        _hovered = hovered;
        ShowActive();
    }

    private void ShowActive() =>
        _thumb.SetDynamicResource(BoxView.ColorProperty, _hovered || _dragging ? ThumbActiveColor : ThumbColor);

    private void Update()
    {
        var scrolls = _target is not null && Width > 0 && Viewport > 0 && MaxScroll > 0.5;
        Opacity = scrolls ? 1 : 0;
        InputTransparent = !scrolls;
        if (!scrolls)
        {
            return;
        }

        _thumb.WidthRequest = ThumbWidth;
        _thumb.TranslationX = (Width - ThumbWidth) * Math.Clamp(_target!.ScrollX / MaxScroll, 0, 1);
    }

    /// <summary>The thumb follows the pointer from wherever the drag started on the strip.</summary>
    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (_target is null || MaxScroll <= 0)
        {
            return;
        }

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _dragStart = _target.ScrollX;
                _dragging = true;
                ShowActive();
                break;
            case GestureStatus.Running:
                var travel = Width - ThumbWidth;
                var x = travel <= 0 ? 0 : _dragStart + e.TotalX * MaxScroll / travel;
                _ = _target.ScrollToAsync(Math.Clamp(x, 0, MaxScroll), 0, animated: false);
                break;
            default:
                _dragging = false;
                ShowActive();
                break;
        }
    }

    /// <summary>A page (the view's width) toward the click, unless the click is on the thumb.</summary>
    private void OnTap(object? sender, TappedEventArgs e)
    {
        if (_target is null || MaxScroll <= 0 || e.GetPosition(this) is not { } point)
        {
            return;
        }

        var thumbStart = _thumb.TranslationX;
        if (point.X >= thumbStart && point.X <= thumbStart + ThumbWidth)
        {
            return;
        }

        var page = point.X < thumbStart ? -Viewport : Viewport;
        _ = _target.ScrollToAsync(Math.Clamp(_target.ScrollX + page, 0, MaxScroll), 0, animated: true);
    }
}
