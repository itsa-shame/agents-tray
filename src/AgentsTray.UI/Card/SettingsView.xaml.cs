namespace AgentsTray.UI.Card;

public partial class SettingsView : ContentView
{
    private bool _inWindow;

    public SettingsView()
    {
        InitializeComponent();
        Arrange();
    }

    /// <summary>
    /// In a window of its own: navigation and page side by side, no header (the title bar names and closes
    /// it). In the card (the default): a header row, the pages as tabs above the page.
    /// </summary>
    public bool InWindow
    {
        get => _inWindow;
        set
        {
            _inWindow = value;
            Arrange();
        }
    }

    /// <summary>Puts the caret in the search box, so typing searches right away.</summary>
    public void FocusQuery() => QueryBox.Focus();

    private void Arrange()
    {
        Header.IsVisible = !_inWindow;
        NavList.IsVisible = _inWindow;
        NavTabs.IsVisible = !_inWindow;
        NavDivider.IsVisible = _inWindow;
        Body.ColumnDefinitions.Clear();
        Body.RowDefinitions.Clear();
        if (_inWindow)
        {
            Body.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Resource("SettingsNavWidth", 200.0))));
            Body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            Place(NavPane, row: 0, column: 0);
            Place(NavDivider, row: 0, column: 1);
            Place(ContentPane, row: 0, column: 2);
            ContentPane.Margin = Resource("SettingsContentMargin", default(Thickness));
        }
        else
        {
            Body.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Body.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            Place(NavPane, row: 0, column: 0);
            Place(ContentPane, row: 1, column: 0);
            ContentPane.Margin = Resource("SettingsCompactContentMargin", default(Thickness));
        }
    }

    /// <summary>A size token from Styles.xaml (the app's merged resources).</summary>
    private static T Resource<T>(string key, T fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true && value is T typed ? typed : fallback;

    private static void Place(View view, int row, int column)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
    }
}
