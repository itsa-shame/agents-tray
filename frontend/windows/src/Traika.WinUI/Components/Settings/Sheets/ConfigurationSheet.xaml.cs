using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Settings.ViewModels;
using Traika.WinUI.Components.Settings.ViewModels.Sheets;

namespace Traika.WinUI.Components.Settings.Sheets;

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
