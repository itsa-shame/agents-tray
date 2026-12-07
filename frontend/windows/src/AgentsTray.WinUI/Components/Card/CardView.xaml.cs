using AgentsTray.WinUI.Components.Card.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace AgentsTray.WinUI.Components.Card;

public sealed partial class CardView : UserControl
{
    public const double CardWidth = 380;

    public CardView(CardViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        Subscriptions.ViewModel = viewModel;
        RequestedTheme = ElementTheme.Dark;
        // The card's menus open where the pointer last pressed (a button, a tile's right click).
        AddHandler(PointerPressedEvent, new PointerEventHandler((_, e) => LastPointer = e.GetCurrentPoint(this).Position),
            true);
        AddHandler(RightTappedEvent, new RightTappedEventHandler((_, e) => LastPointer = e.GetPosition(this)), true);
        viewModel.AddingChanged += (_, _) =>
        {
            if (viewModel.Adding) DispatcherQueue.TryEnqueue(() => NameBox.Focus(FocusState.Programmatic));
        };
    }

    public CardViewModel ViewModel { get; }

    /// <summary>The card without the window around it (what screenshots capture).</summary>
    public UIElement SurfaceElement => Surface;

    /// <summary>Where the pointer last pressed in the card; null before the first press.</summary>
    public Point? LastPointer { get; private set; }

    /// <summary>The element the card's menus are placed against.</summary>
    public FrameworkElement MenuAnchor()
    {
        return this;
    }

    /// <summary>WinUI's own controls (text boxes, menus, scroll bars) follow the desktop's app theme.</summary>
    public void ApplyTheme(bool light)
    {
        RequestedTheme = light ? ElementTheme.Light : ElementTheme.Dark;
    }

    /// <summary>The height the card wants at <see cref="CardWidth" />, before the screen limits it.</summary>
    public double DesiredHeight()
    {
        Surface.Measure(new Size(CardWidth, double.PositiveInfinity));
        var scrollShortfall = MainPanel.Visibility == Visibility.Visible && MainScroll.Content is UIElement content
            ? Math.Max(0, content.DesiredSize.Height - MainScroll.DesiredSize.Height)
            : 0;
        return Math.Ceiling(Surface.DesiredSize.Height + scrollShortfall);
    }

}
