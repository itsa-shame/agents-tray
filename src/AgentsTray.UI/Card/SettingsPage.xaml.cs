namespace AgentsTray.UI.Card;

public partial class SettingsPage : ContentPage
{
    /// <summary>The window's size in device-independent units: the navigation beside a page that fits without scrolling.</summary>
    public static readonly Size WindowSize = new(760, 540);

    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        SettingsPanel.InWindow = true;
    }

    /// <summary>The element screenshots capture.</summary>
    public VisualElement Surface => SurfaceBorder;

    public void FocusQuery() => SettingsPanel.FocusQuery();
}
