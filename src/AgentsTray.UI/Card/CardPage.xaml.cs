using AgentsTray.UI.Controls;

namespace AgentsTray.UI.Card;

public partial class CardPage : ContentPage, ITipHost, IMenuHost
{
    public const double CardWidth = 380;

    /// <summary>The layer session tips are drawn on.</summary>
    public TipLayer Tips => TipOverlay;

    /// <summary>The layer the card's menus are drawn on.</summary>
    public MenuLayer Menus => MenuOverlay;

    /// <summary>The session history inside the card keeps one height (up to the screen's) while its results change.</summary>
    public const double SearchHeight = 560;

    public CardPage(CardViewModel viewModel)
    {
        InitializeComponent();
        // A panel that opens in a window of its own is not kept in the card: a second view bound to the same view model
        // answers every change it makes (on GTK the two query boxes on one Query sent text back and forth until the app
        // hung with gigabytes of memory).
        if (!viewModel.SearchInCard)
        {
            SearchHost.Content = null;
        }

        if (!viewModel.SettingsInCard)
        {
            SettingsHost.Content = null;
        }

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

    /// <summary>
    /// The height the card wants at <see cref="CardWidth"/>, before the screen limits it: what is inside the
    /// surface, since a shell may size the surface itself to the window (Linux), which must not feed back.
    /// </summary>
    public double DesiredHeight()
    {
        var chrome = SurfaceBorder.Padding.VerticalThickness + 2 * SurfaceBorder.StrokeThickness;
        var inner = CardWidth - SurfaceBorder.Padding.HorizontalThickness - 2 * SurfaceBorder.StrokeThickness;
        var size = ((IView)SurfaceContent).Measure(inner, double.PositiveInfinity);
        return Math.Ceiling(size.Height + chrome + ScrollShortfall());
    }

    /// <summary>
    /// How much less the sections' scroll area asked for than its content needs. A ScrollView measures its
    /// content at an unlimited height; on Windows and macOS it then asks for all of it, but the GTK backend
    /// asks for at most 50 and leaves the height to the parent, which here is the card sized from this very
    /// measure (the card showed one section header and nothing under it). Zero where the two agree.
    /// </summary>
    private double ScrollShortfall()
    {
        if (!MainPanel.IsVisible || MainScroll.Content is not IView content)
        {
            return 0;
        }

        var wanted = content.DesiredSize.Height + MainScroll.Padding.VerticalThickness;
        return Math.Max(0, wanted - ((IView)MainScroll).DesiredSize.Height);
    }
}
