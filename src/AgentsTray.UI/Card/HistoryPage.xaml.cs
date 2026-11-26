namespace AgentsTray.UI.Card;

public partial class HistoryPage : ContentPage
{
    /// <summary>The window's size in device-independent units; room for the folder tabs and long titles.</summary>
    public static readonly Size WindowSize = new(720, 600);

    public HistoryPage(SessionSearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        SearchPanel.ShowHeader = false;
    }

    /// <summary>The element screenshots capture.</summary>
    public VisualElement Surface => SurfaceBorder;

    public void FocusQuery() => SearchPanel.FocusQuery();
}
