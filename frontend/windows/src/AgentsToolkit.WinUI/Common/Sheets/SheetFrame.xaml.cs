using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;

namespace AgentsToolkit.WinUI.Common.Sheets;

public sealed partial class SheetFrame : UserControl
{
    /// <summary>The size each sheet was dragged to, by its id, until the app quits.</summary>
    private static readonly Dictionary<string, Size> Sizes = [];

    private readonly Size _opening;
    private Size _start;

    /// <param name="body">The step's page: the sheet's own view.</param>
    public SheetFrame(SheetViewModel viewModel, UIElement body)
    {
        ViewModel = viewModel;
        InitializeComponent();
        BodyHost.Child = body;
        // The card's style caps it at its opening size; a drag raises the caps, and the window still bounds it.
        _opening = new Size(Card.MaxWidth, Card.MaxHeight);
        if (Sizes.TryGetValue(viewModel.Id, out var size)) Resize(size);
        Grip.Started += () => _start = new Size(Card.ActualWidth, Card.ActualHeight);
        Grip.Dragged += OnGripDragged;
        KeyDown += OnKeyDown;
        Loaded += (_, _) => FocusFirst();
    }

    public SheetViewModel ViewModel { get; }

    /// <summary>Esc closes the sheet, not the window under it.</summary>
    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Escape) return;

        ViewModel.Close();
        e.Handled = true;
    }

    /// <summary>The focus moves into the card, so keys reach the sheet and not the page under it.</summary>
    private void FocusFirst()
    {
        if (FocusManager.FindFirstFocusableElement(BodyHost) is Control first)
            first.Focus(FocusState.Programmatic);
        else if (FocusManager.FindFirstFocusableElement(Card) is Control any)
            any.Focus(FocusState.Programmatic);
    }

    private void OnGripDragged(Point moved)
    {
        var margin = Card.Margin;
        var room = new Size(Math.Max(0, Room.ActualWidth - margin.Left - margin.Right),
            Math.Max(0, Room.ActualHeight - margin.Top - margin.Bottom));
        var size = SheetSizes.Resized(_start, moved, _opening, room);
        Resize(size);
        Sizes[ViewModel.Id] = size;
    }

    /// <summary>The card stretches up to its caps, so a smaller window still fits it.</summary>
    private void Resize(Size size)
    {
        Card.MaxWidth = size.Width;
        Card.MaxHeight = size.Height;
    }
}
