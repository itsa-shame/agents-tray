"""The tiles page (UI/Components/Settings/ViewModels/SettingsViewModel.Tiles.cs).

The view (by number, tiles, icons, list) and a table of every subscription with a check box to show its tile and its
background; the selected row's colours sit over the rows: under a table that grows they left the window. Everything is
drafted (OK / Apply save it), like the other pages; the card's tile menu and view menu save at once.
"""

from __future__ import annotations

import dataclasses
from collections.abc import Mapping

from agents_toolkit.domain import agents, tile_looks
from agents_toolkit.domain import draft as drafts
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings import settings_keys as keys
from agents_toolkit.presentation.settings.rows import TileSettingsRow, TileSwatch
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.protocol.models import SettingsDraft, TileColor, TileLook, TileMode, ViewChoice

AUTO_VIEW = "auto"
"""The view select's "By their number": no view of the three is fixed."""
_VIEW_MODES = (TileMode.ROW, TileMode.TWO_ROWS, TileMode.LIST)


class TilesPart(SettingsBase):
    _selected_tile_id: str | None
    _tile_background_label: str
    _tile_rows: tuple[TileSettingsRow, ...]
    _tile_swatches: tuple[TileSwatch, ...]

    def _init_tiles(self) -> None:
        self._selected_tile_id = None
        self._tile_background_label = ""
        self._tile_rows = ()
        self._tile_swatches = ()

    @property
    def view_options(self) -> tuple[SelectOption[TileMode | str], ...]:
        t = self._t
        return (
            SelectOption(AUTO_VIEW, t.view_auto),
            *(SelectOption(mode, t.view_name(mode)) for mode in _VIEW_MODES),
        )

    @property
    def selected_view(self) -> TileMode | str:
        """The card's view as drafted, else saved."""
        if self._draft.view is not None:
            view = self._draft.view.mode
        else:
            view = self._config.subscription_view if self._config is not None else None
        return view if view is not None else AUTO_VIEW

    @property
    def tile_view_tip(self) -> str:
        """What "By their number" means: tiles, icons or the list."""
        return f"{self._t.view_auto}: {self._t.view_auto_detail}"

    @property
    def tile_rows(self) -> tuple[TileSettingsRow, ...]:
        return self._tile_rows

    @property
    def tile_swatches(self) -> tuple[TileSwatch, ...]:
        return self._tile_swatches

    @property
    def has_tile_rows(self) -> bool:
        return len(self._tile_rows) > 0

    @property
    def has_no_tile_rows(self) -> bool:
        return not self.has_tile_rows

    @property
    def tile_background_label(self) -> str:
        """ "Background of “Work”:" over the colours; empty without a row."""
        return self._tile_background_label

    @property
    def has_selected_tile_row(self) -> bool:
        return self._selected_tile_row_id is not None

    @property
    def can_show_all_tiles(self) -> bool:
        """Some tile is hidden (as drafted): "Show all" is enabled."""
        return any(not row.is_shown for row in self._tile_rows)

    @property
    def _selected_tile_row_id(self) -> str | None:
        """The selected row, else the first one: the colours always belong to a row."""
        if self._selected_tile_id is not None and self._tile(self._selected_tile_id) is not None:
            return self._selected_tile_id
        return self._tiles[0].key if self._tiles else None

    def show_all_tiles(self) -> None:
        """ "Show all": every hidden tile shown, drafted."""
        self._change(self._showing_all)

    def toggle_tile(self, account_id: str) -> None:
        """A row's check box: its tile shown or hidden."""
        self._selected_tile_id = account_id
        look = self._shown_look(account_id)
        self._change_tile(account_id, dataclasses.replace(look, hidden=not look.hidden))

    def select_tile_row(self, account_id: str) -> None:
        self._selected_tile_id = account_id
        self._update_tiles()

    def choose_tile_color(self, color: TileColor) -> None:
        """A swatch: the selected row's background."""
        selected = self._selected_tile_row_id
        if selected is not None:
            self._change_tile(selected, dataclasses.replace(self._shown_look(selected), color=color))

    def choose_view(self, view: TileMode | str) -> None:
        """The view select: how the card shows the subscriptions (AUTO_VIEW: by their number)."""
        self._change(self._with_draft(view=ViewChoice(mode=view if isinstance(view, TileMode) else None)))

    def _shown_look(self, account_id: str) -> TileLook:
        """A tile's look as the page shows it: the drafted one, else the saved one."""
        config = self._config
        return drafts.look_of(self._draft, config, account_id) if config is not None else tile_looks.DEFAULT_LOOK

    def _showing_all(self, current: SettingsDraft) -> SettingsDraft:
        looks: Mapping[str, TileLook] = current.tiles if current.tiles is not None else tile_looks.NONE
        for tile in self._tiles:
            look = self._shown_look(tile.key)
            if look.hidden:
                looks = tile_looks.with_look(looks, tile.key, dataclasses.replace(look, hidden=False))
        return dataclasses.replace(current, tiles=looks)

    def _change_tile(self, account_id: str, look: TileLook) -> None:
        def change(current: SettingsDraft) -> SettingsDraft:
            looks = current.tiles if current.tiles is not None else tile_looks.NONE
            return dataclasses.replace(current, tiles=tile_looks.with_look(looks, account_id, look))

        self._change(change)

    def _update_tiles(self) -> None:
        t = self._t
        selected = self._selected_tile_row_id
        self._set("tile_rows", tuple(self._tile_row(tile, selected) for tile in self._tiles))
        color = self._shown_look(selected).color if selected is not None else TileColor.NONE
        self._set(
            "tile_swatches",
            tuple(
                TileSwatch(color=swatch, name=t.tile_color_name(swatch), is_checked=swatch == color)
                for swatch in tile_looks.ALL_COLORS
            ),
        )
        selected_tile = self._tile(selected) if selected is not None else None
        self._set("tile_background_label", t.tile_background_for(selected_tile.list_name) if selected_tile else "")
        self.changed(
            "view_options",
            "selected_view",
            "tile_view_tip",
            "has_tile_rows",
            "has_no_tile_rows",
            "has_selected_tile_row",
            "can_show_all_tiles",
        )

    def _tile_row(self, tile: AccountRow, selected: str | None) -> TileSettingsRow:
        look = self._shown_look(tile.key)
        return TileSettingsRow(
            id=tile.key,
            name=tile.list_name,
            agent=tile.agent,
            agent_name=agents.display_name(tile.agent),
            is_shown=not look.hidden,
            color=look.color,
            is_selected=tile.key == selected,
            is_match=keys.tile(tile.key) in self._match.keys,
        )
