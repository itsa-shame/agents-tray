using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Settings.ViewModels;
using Traika.WinUI.Components.Settings.ViewModels.Sheets;

namespace Traika.WinUI.Components.Settings.Sheets;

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
