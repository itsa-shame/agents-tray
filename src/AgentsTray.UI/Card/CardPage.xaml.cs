namespace AgentsTray.UI.Card;

public partial class CardPage : ContentPage, ITipHost
{
    public const double CardWidth = 380;

    /// <summary>The layer session tips are drawn on.</summary>
    public TipLayer Tips => TipOverlay;

    /// <summary>The session history inside the card keeps one height (up to the screen's) while its results change.</summary>
    public const double SearchHeight = 560;

    public CardPage(CardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        viewModel.AddingChanged += (_, _) =>
        {
            if (viewModel.Adding)
            {
                Dispatcher.Dispatch(() => NameBox.Focus());
            }
        };
        viewModel.SearchingChanged += (_, _) =>
        {
            if (viewModel.ShowSearchPanel)
            {
                Dispatcher.Dispatch(SearchPanel.FocusQuery);
            }
        };
    }

    /// <summary>The element screenshots capture (the card without the window around it).</summary>
    public VisualElement Surface => SurfaceBorder;

    /// <summary>The height the card wants at <see cref="CardWidth"/>, before the screen limits it.</summary>
    public double DesiredHeight()
    {
        var size = ((IView)SurfaceBorder).Measure(CardWidth, double.PositiveInfinity);
        return Math.Ceiling(size.Height);
    }
}
