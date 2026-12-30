using AgentsToolkit.UI.Components.History.ViewModels;
using AgentsToolkit.UI.Components.Menus;
using AgentsToolkit.UI.Components.Tips;

namespace AgentsToolkit.UI.Components.History;

public partial class HistoryPage : ContentPage, ITipHost, IMenuHost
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

    /// <summary>The layer a folder tab's menu is drawn on.</summary>
    public MenuLayer Menus => MenuOverlay;

    /// <summary>The layer session tips are drawn on.</summary>
    public TipLayer Tips => TipOverlay;

    public void FocusQuery()
    {
        SearchPanel.FocusQuery();
    }
}