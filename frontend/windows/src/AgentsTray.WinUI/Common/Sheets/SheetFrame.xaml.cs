using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace AgentsTray.WinUI.Common.Sheets;

public sealed partial class SheetFrame : UserControl
{
    /// <param name="body">The step's page: the sheet's own view.</param>
    public SheetFrame(SheetViewModel viewModel, UIElement body)
    {
        ViewModel = viewModel;
        InitializeComponent();
        BodyHost.Child = body;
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
}
