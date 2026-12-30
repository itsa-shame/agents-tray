using AgentsToolkit.UI.Components.Settings.ViewModels;

namespace AgentsToolkit.UI.Components.Settings;

public partial class SettingsPage : ContentPage
{
    /// <summary>The window's size in device-independent units: the tree beside a page that fits without scrolling.</summary>
    public static readonly Size WindowSize = new(800, 560);

    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        SettingsPanel.InWindow = true;
    }

    /// <summary>The element screenshots capture.</summary>
    public VisualElement Surface => SurfaceBorder;

    public void FocusQuery()
    {
        SettingsPanel.FocusQuery();
    }

    /// <summary>Esc: closes a select's list first; true when one was open.</summary>
    public bool DismissPopup()
    {
        return SettingsPanel.DismissPopup();
    }
}