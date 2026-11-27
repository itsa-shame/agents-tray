namespace AgentsTray.UI.Card;

public partial class SubscriptionsView : ContentView
{
    public SubscriptionsView()
    {
        InitializeComponent();
        TileStrip.Attach(TileScroll);
        TileArea.SizeChanged += (_, _) => FitList();
        Details.SizeChanged += (_, _) => FitList();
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
