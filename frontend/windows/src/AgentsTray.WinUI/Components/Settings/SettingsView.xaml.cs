using System.ComponentModel;
using AgentsTray.WinUI.Components.Settings.ViewModels;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsTray.WinUI.Components.Settings;

public sealed partial class SettingsView : UserControl
{
    /// <summary>The window's size in device-independent units: the tree beside a page that fits without scrolling.</summary>
    public static readonly Size WindowSize = new(800, 560);

    private bool _folderFormShown;
    private bool _transferFormShown;

    public SettingsView(SettingsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        Machines.ViewModel = viewModel.Machines;
        FolderSync.ViewModel = viewModel.FolderSync;
        Mutagen.ViewModel = viewModel.Mutagen;
        Memory.ViewModel = viewModel.Memory;
        viewModel.PropertyChanged += OnViewModelChanged;
        Unloaded += (_, _) => viewModel.PropertyChanged -= OnViewModelChanged;
    }

    public SettingsViewModel ViewModel { get; }

    /// <summary>Puts the caret in the search box, so typing searches right away.</summary>
    public void FocusQuery()
    {
        QueryBox.Focus(FocusState.Programmatic);
    }

    /// <summary>
    ///     A subscription form that opens ("+") is scrolled into sight. Only when it opens: the flags are raised on every
    ///     refresh, and scrolling back each time would fight the user's own scrolling.
    /// </summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.ShowFolderAddForm))
            _folderFormShown = RevealWhenOpened(FolderForm, ViewModel.ShowFolderAddForm, _folderFormShown);
        if (e.PropertyName == nameof(SettingsViewModel.ShowTransferForm))
            _transferFormShown = RevealWhenOpened(TransferForm, ViewModel.ShowTransferForm, _transferFormShown);
    }

    /// <summary>After the layout that shows the form, so its place is known.</summary>
    private bool RevealWhenOpened(FrameworkElement form, bool shown, bool wasShown)
    {
        if (shown && !wasShown) DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => form.StartBringIntoView());

        return shown;
    }
}
