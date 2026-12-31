using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Settings.ViewModels;
using Traika.WinUI.Components.Settings.ViewModels.Sheets;

namespace Traika.WinUI.Components.Settings.Sheets;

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
