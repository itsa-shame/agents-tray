using System.Windows.Input;
using AgentsTray.Core.Services.Settings.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Presentation;

namespace AgentsTray.UI.Card;

/// <summary>
///     A row of the tiles table: shown or hidden (check box), the agent's mark and the name, the agent, the
///     background.
/// </summary>
public sealed record TileSettingsRow(
    string Id,
    string Name,
    AgentKind Agent,
    string AgentName,
    bool IsShown,
    TileColor Color,
    bool IsSelected,
    bool IsMatch,
    ICommand Toggle,
    ICommand Select);

/// <summary>A background to pick for the selected row; the row's current one is ringed.</summary>
public sealed record TileSwatch(TileColor Color, string Name, bool IsChecked, ICommand Choose)
{
    public bool IsNone => Color == TileColor.None;
}

/// <summary>A choice of how the card shows the subscriptions: by their number (<see cref="Mode" /> null) or one view.</summary>
public sealed record ViewOption(TileMode? Mode, string Text, string Detail, bool IsChecked, ICommand Choose);

/// <summary>
///     The tiles page: the view (by number, tiles, icons, list) and a table of every subscription with a check box to
///     show its tile and its background; the selected row's colours sit under the table. Everything is drafted (OK /
///     Apply save it), like the other pages; the card's tile menu and view menu save at once.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static readonly TileMode?[] ViewModes = [null, TileMode.Row, TileMode.TwoRows, TileMode.List];
    private ICommand? _chooseTileColor;
    private ICommand? _chooseView;
    private ICommand? _selectTile;
    private string? _selectedTileId;
    private ICommand? _showAllTiles;
    private string _tileBackgroundLabel = "";
    private IReadOnlyList<TileSettingsRow> _tileRows = [];
    private IReadOnlyList<TileSwatch> _tileSwatches = [];

    private ICommand? _toggleTile;
    private IReadOnlyList<ViewOption> _viewOptions = [];

    public IReadOnlyList<ViewOption> ViewOptions
    {
        get => _viewOptions;
        private set => SetList(ref _viewOptions, value);
    }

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

    public ICommand ShowAllTilesCommand => _showAllTiles ??= new Command(ShowAllTiles);

    private ICommand ToggleTileCommand => _toggleTile ??= new Command<string>(ToggleTile);

    private ICommand SelectTileCommand => _selectTile ??= new Command<string>(SelectTileRow);

    private ICommand ChooseTileColorCommand => _chooseTileColor ??= new Command(parameter =>
    {
        if (parameter is TileColor color) ChooseTileColor(color);
    });

    private ICommand ChooseViewCommand => _chooseView ??= new Command(parameter =>
        Change(draft => draft with { View = new ViewChoice(parameter is TileMode mode ? mode : null) }));

    /// <summary>The selected row, else the first one: the colours always belong to a row.</summary>
    private string? SelectedTileRowId =>
        _selectedTileId is { } id && Tile(id) is not null ? id : _tiles.FirstOrDefault()?.Id;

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
                .Where(tile => ShownLook(tile.Id).Hidden)
                .Aggregate(draft.Tiles ?? TileLooks.None,
                    (looks, tile) => looks.With(tile.Id, ShownLook(tile.Id) with { Hidden = false }))
        });
    }

    private void ChangeTile(string id, TileLook look)
    {
        Change(draft => draft with { Tiles = (draft.Tiles ?? TileLooks.None).With(id, look) });
    }

    private void UpdateTiles()
    {
        var view = _draft.View is { } choice ? choice.Mode : _config?.SubscriptionView;
        ViewOptions = ViewModes
            .Select(mode => new ViewOption(mode, mode is { } m ? T.ViewName(m) : T.ViewAuto,
                mode is null ? T.ViewAutoDetail : "", mode == view,
                ChooseViewCommand))
            .ToList();

        var selected = SelectedTileRowId;
        TileRows = _tiles.Select(tile =>
        {
            var look = ShownLook(tile.Id);
            return new TileSettingsRow(tile.Id, tile.Name, tile.Agent, AgentKinds.DisplayName(tile.Agent), !look.Hidden,
                look.Color,
                tile.Id == selected, _match.Keys.Contains(SettingsKeys.Tile(tile.Id)), ToggleTileCommand,
                SelectTileCommand);
        }).ToList();

        var color = selected is null ? TileColor.None : ShownLook(selected).Color;
        TileSwatches = TileColors.All
            .Select(c => new TileSwatch(c, T.TileColorName(c), c == color, ChooseTileColorCommand)).ToList();
        TileBackgroundLabel = selected is not null && Tile(selected) is { } tile ? T.TileBackgroundFor(tile.Name) : "";
        Raise(nameof(HasTileRows));
        Raise(nameof(HasNoTileRows));
        Raise(nameof(HasSelectedTileRow));
        Raise(nameof(CanShowAllTiles));
    }
}