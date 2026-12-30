using AgentsToolkit.WinUI.Components.Settings.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Settings.Sheets;

public sealed partial class ConfigurationSheet : UserControl
{
    /// <param name="settings">The settings: the name, the flag and variable editors and the check are theirs.</param>
    public ConfigurationSheet(ConfigurationSheetViewModel viewModel, SettingsViewModel settings)
    {
        ViewModel = viewModel;
        Settings = settings;
        InitializeComponent();
    }

    public ConfigurationSheetViewModel ViewModel { get; }

    public SettingsViewModel Settings { get; }
}
