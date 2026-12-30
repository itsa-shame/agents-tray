using System.ComponentModel;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Settings.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.Settings;

public sealed partial class SettingsView : UserControl
{
    /// <summary>The window's size in device-independent units: the whole tree beside a page that fits without scrolling.</summary>
    public static readonly Size WindowSize = new(1040, 720);

    public SettingsView(SettingsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        Machines.ViewModel = viewModel.Machines;
        FolderSync.ViewModel = viewModel.FolderSync;
        Mutagen.ViewModel = viewModel.Mutagen;
        Memory.ViewModel = viewModel.Memory;
        Toolkit.ViewModel = viewModel.Toolkit;
        Mcp.ViewModel = viewModel;
        viewModel.PropertyChanged += OnViewModelChanged;
        Unloaded += (_, _) => viewModel.PropertyChanged -= OnViewModelChanged;
        ShowSheet();
    }

    public SettingsViewModel ViewModel { get; }

    /// <summary>How much of the open page lies outside the window until it is scrolled: 0 by design (docs/design.md).</summary>
    public double HiddenHeight => PageScroll.ScrollableHeight;

    /// <summary>The same of the tree with its sections open.</summary>
    public double HiddenNavHeight => NavScroll.ScrollableHeight;

    /// <summary>Puts the caret in the search box, so typing searches right away.</summary>
    public void FocusQuery()
    {
        QueryBox.Focus(FocusState.Programmatic);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.Sheet)) ShowSheet();
    }

    /// <summary>The open sheet in its frame over the window (docs/settings-sheets/PLAN.md); none clears the layer.</summary>
    private void ShowSheet()
    {
        SheetLayer.Child = ViewModel.Sheet is { } sheet
            ? new SheetFrame(sheet, SettingsSheets.Body(sheet, ViewModel))
            : null;
    }
}
