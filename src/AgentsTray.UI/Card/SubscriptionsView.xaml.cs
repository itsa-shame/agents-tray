namespace AgentsTray.UI.Card;

public partial class SubscriptionsView : ContentView
{
    /// <summary>How far a new page of tiles slides in from (26, the golden scale's step past 16) and how long it takes.</summary>
    private const double PageSlide = 26;
    private const uint PageSlideMilliseconds = 180;

    private CardViewModel? _viewModel;

    public SubscriptionsView()
    {
        InitializeComponent();
        TileStrip.Attach(TileScroll);
        TileArea.SizeChanged += (_, _) => FitList();
        Details.SizeChanged += (_, _) => FitList();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_viewModel is not null)
        {
            _viewModel.PageTurned -= OnPageTurned;
        }

        _viewModel = BindingContext as CardViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PageTurned += OnPageTurned;
        }
    }

    /// <summary>
    /// The new page is already in place: it slides in from the side it was turned to and fades in, so turning reads as
    /// movement. A turn while one runs starts over from the new side.
    /// </summary>
    private async void OnPageTurned(object? sender, int direction)
    {
        TileRowsHost.CancelAnimations();
        TileRowsHost.TranslationX = PageSlide * Math.Sign(direction);
        TileRowsHost.Opacity = 0;
        await Task.WhenAll(
            TileRowsHost.TranslateToAsync(0, 0, PageSlideMilliseconds, Easing.CubicOut),
            TileRowsHost.FadeToAsync(1, PageSlideMilliseconds, Easing.CubicOut));
    }

    /// <summary>
    /// The list takes exactly the height of the tile area and the details together (they stay in the layout unseen),
    /// so its lines scroll instead of growing the card, and switching between the tiles and the list keeps its size.
    /// </summary>
    private void FitList()
    {
        if (TileArea.Height <= 0)
        {
            return;
        }

        var height = TileArea.Height + (Details.Height > 0 ? ((Grid)TileArea.Parent).RowSpacing + Details.Height : 0);
        if (Math.Abs(TileList.HeightRequest - height) >= 0.5)
        {
            TileList.HeightRequest = height;
        }
    }
}
