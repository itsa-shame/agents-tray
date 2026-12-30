using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The tiles page: the view (by number, tiles, icons, list) and a table of every subscription with a check box to
///     show its tile and its background; the selected row's colours sit over the rows: under a table that grows they left the window. Everything is drafted (OK /
///     Apply save it), like the other pages; the card's tile menu and view menu save at once.
/// </summary>
public sealed partial class SettingsViewModel
{
    /// <summary>The view select's "By their number": no view of the four is fixed.</summary>
    private const string AutoView = "auto";

    private static readonly TileMode[] ViewModes = [TileMode.Row, TileMode.TwoRows, TileMode.List];
    private ICommand? _chooseTileColor;
    private ICommand? _chooseView;
    private ICommand? _selectTile;
    private string? _selectedTileId;
    private ICommand? _showAllTiles;
    private string _tileBackgroundLabel = "";
    private IReadOnlyList<TileSettingsRow> _tileRows = [];
    private IReadOnlyList<TileSwatch> _tileSwatches = [];

    private ICommand? _toggleTile;

    public IReadOnlyList<SelectOption> ViewOptions =>
        [new(AutoView, T.ViewAuto), .. ViewModes.Select(mode => new SelectOption(mode, T.ViewName(mode)))];

    /// <summary>The card's view as drafted, else saved.</summary>
    public object SelectedView => (_draft.View is { } choice ? choice.Mode : _config?.SubscriptionView) is { } mode ? mode : AutoView;

    /// <summary>What "By their number" means: tiles, icons or the list.</summary>
    public string TileViewTip => $"{T.ViewAuto}: {T.ViewAutoDetail}";

    public IReadOnlyList<TileSettingsRow> TileRows
    {
        get => _tileRows;
        private set => SetList(ref _tileRows, value);
    }

    public IReadOnlyList<TileSwatch> TileSwatches
    {
        get => _tileSwatches;
        private set => SetList(ref _tileSwatches, value);
    }

    public bool HasTileRows => TileRows.Count > 0;

    public bool HasNoTileRows => !HasTileRows;

    /// <summary>"Background of “Work”:" over the colours; empty without a row.</summary>
    public string TileBackgroundLabel
    {
        get => _tileBackgroundLabel;
        private set => Set(ref _tileBackgroundLabel, value);
    }

    public bool HasSelectedTileRow => SelectedTileRowId is not null;

    /// <summary>Some tile is hidden (as drafted): "Show all" is enabled.</summary>
    public bool CanShowAllTiles => TileRows.Any(row => !row.IsShown);

    public ICommand ShowAllTilesCommand => _showAllTiles ??= new RelayCommand(ShowAllTiles);

    private ICommand ToggleTileCommand => _toggleTile ??= new RelayCommand<string>(ToggleTile);

    private ICommand SelectTileCommand => _selectTile ??= new RelayCommand<string>(SelectTileRow);

    private ICommand ChooseTileColorCommand => _chooseTileColor ??= new RelayCommand<object?>(parameter =>
    {
        if (parameter is TileColor color) ChooseTileColor(color);
    });

    public ICommand ChooseViewCommand => _chooseView ??= new RelayCommand<object?>(parameter =>
        Change(draft => draft with { View = new ViewChoice(parameter is TileMode mode ? mode : null) }));

    /// <summary>The selected row, else the first one: the colours always belong to a row.</summary>
    private string? SelectedTileRowId =>
        _selectedTileId is { } id && Tile(id) is not null ? id : _tiles.FirstOrDefault()?.Key;

    /// <summary>The settings open on <paramref name="page" /> ("Tile settings…" in the card's menus).</summary>
    public void ShowPage(SettingsPageId page)
    {
        SelectPage(page);
    }

    /// <summary>A tile's look as the page shows it: the drafted one, else the saved one.</summary>
    private TileLook ShownLook(string id)
    {
        return _config is { } config ? _draft.LookOf(config, id) : TileLook.Default;
    }

    private void ToggleTile(string id)
    {
        _selectedTileId = id;
        var look = ShownLook(id);
        ChangeTile(id, look with { Hidden = !look.Hidden });
    }

    private void SelectTileRow(string id)
    {
        _selectedTileId = id;
        UpdateTiles();
    }

    private void ChooseTileColor(TileColor color)
    {
        if (SelectedTileRowId is { } id) ChangeTile(id, ShownLook(id) with { Color = color });
    }

    private void ShowAllTiles()
    {
        Change(draft => draft with
        {
            Tiles = _tiles
                .Where(tile => ShownLook(tile.Key).Hidden)
                .Aggregate(draft.Tiles ?? TileLooks.None,
                    (looks, tile) => looks.With(tile.Key, ShownLook(tile.Key) with { Hidden = false }))
        });
    }

    private void ChangeTile(string id, TileLook look)
    {
        Change(draft => draft with { Tiles = (draft.Tiles ?? TileLooks.None).With(id, look) });
    }

    private void UpdateTiles()
    {
        var selected = SelectedTileRowId;
        TileRows = _tiles.Select(tile =>
        {
            var look = ShownLook(tile.Key);
            return new TileSettingsRow(tile.Key, tile.ListName, tile.Agent, AgentKinds.DisplayName(tile.Agent), !look.Hidden,
                look.Color,
                tile.Key == selected, _match.Keys.Contains(SettingsKeys.Tile(tile.Key)), ToggleTileCommand,
                SelectTileCommand);
        }).ToList();

        var color = selected is null ? TileColor.None : ShownLook(selected).Color;
        TileSwatches = TileColors.All
            .Select(c => new TileSwatch(c, T.TileColorName(c), c == color, ChooseTileColorCommand)).ToList();
        TileBackgroundLabel = selected is not null && Tile(selected) is { } tile ? T.TileBackgroundFor(tile.ListName) : "";
        Raise(nameof(ViewOptions));
        Raise(nameof(SelectedView));
        Raise(nameof(TileViewTip));
        Raise(nameof(HasTileRows));
        Raise(nameof(HasNoTileRows));
        Raise(nameof(HasSelectedTileRow));
        Raise(nameof(CanShowAllTiles));
    }
}