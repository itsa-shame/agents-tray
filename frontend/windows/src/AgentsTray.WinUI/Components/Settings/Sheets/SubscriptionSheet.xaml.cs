using AgentsTray.WinUI.Components.Settings.ViewModels;
using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Settings.Sheets;

public sealed partial class SubscriptionSheet : UserControl
{
    /// <param name="settings">The settings: the browser profile's select and buttons are theirs.</param>
    public SubscriptionSheet(SubscriptionSheetViewModel viewModel, SettingsViewModel settings)
    {
        ViewModel = viewModel;
        Settings = settings;
        InitializeComponent();
    }

    public SubscriptionSheetViewModel ViewModel { get; }

    public SettingsViewModel Settings { get; }
}
