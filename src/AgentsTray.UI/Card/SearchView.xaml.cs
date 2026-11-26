namespace AgentsTray.UI.Card;

public partial class SearchView : ContentView
{
    public SearchView()
    {
        InitializeComponent();
    }

    /// <summary>The title row with its close button; a window has its own title bar instead.</summary>
    public bool ShowHeader
    {
        get => Header.IsVisible;
        set => Header.IsVisible = value;
    }

    /// <summary>Puts the caret in the query field, so typing starts the search right away.</summary>
    public void FocusQuery() => QueryBox.Focus();
}
