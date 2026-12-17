using AgentsTray.WinUI.Components.Settings.ViewModels;
using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Settings.Sheets;

public sealed partial class VersionsSheet : UserControl
{
    /// <param name="settings">The settings: the method, the version and the plans are theirs.</param>
    public VersionsSheet(VersionsSheetViewModel viewModel, SettingsViewModel settings)
    {
        ViewModel = viewModel;
        Settings = settings;
        InitializeComponent();
    }

    public VersionsSheetViewModel ViewModel { get; }

    public SettingsViewModel Settings { get; }
}
