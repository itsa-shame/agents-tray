using AgentsToolkit.WinUI.Components.Card.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Card;

public sealed partial class SubscriptionsView : UserControl
{
    private CardViewModel? _viewModel;

    public SubscriptionsView()
    {
        InitializeComponent();
        TileArea.SizeChanged += (_, _) => FitList();
        Details.SizeChanged += (_, _) => FitList();
    }

    /// <summary>The card's view model; set once by the card.</summary>
    public CardViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The subscriptions view has no view model yet.");
        set
        {
            _viewModel = value;
            Bindings.Update();
        }
    }

    /// <summary>
    ///     The list takes exactly the height of the tile area and the details together (they stay in the layout unseen), so
    ///     its lines scroll instead of growing the card, and switching between the tiles and the list keeps its size.
    /// </summary>
    private void FitList()
    {
        var height = TileArea.ActualHeight + (Details.ActualHeight > 0 ? 6 + Details.ActualHeight : 0);
        if (height > 0 && Math.Abs(TileList.Height - height) >= 0.5) TileList.Height = height;
    }
}
