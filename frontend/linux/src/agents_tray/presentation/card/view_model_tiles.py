"""The card's subscription tiles: their rows, pages, views, list search and tile menus
(UI/Components/Card/ViewModels/CardViewModel.cs, the tiles' part)."""

from __future__ import annotations

import dataclasses
from collections.abc import Sequence

from agents_tray.design import icons
from agents_tray.domain import accounts as account_rules
from agents_tray.domain import agents, launch, tile_looks
from agents_tray.domain import launch_methods as methods_rules
from agents_tray.presentation.card import card_rows, tile_layout
from agents_tray.presentation.card.items import AccountItem, PageDot, TileRowItem
from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.card.settings_port import PublishedState
from agents_tray.presentation.card.view_model_state import CardState
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import (
    AgentKind,
    LaunchAppsSnapshot,
    SessionsSnapshot,
    TileColor,
    TileLook,
    TileMode,
)


def account_rows(
    snapshot: SessionsSnapshot,
    state: PublishedState,
    texts: Texts,
    show_agent: bool,
    apps: LaunchAppsSnapshot | None = None,
) -> list[AccountRow]:
    """Every subscription of every installed agent (its executable found), Claude's first; an agent that is not
    installed shows none, whatever subscriptions it has. A main subscription that is not signed in yet shows too: "New
    agent" on it starts the agent, which asks for the sign-in. A subscription is the default when its agent is the
    default agent and it is that agent's default subscription. `apps`: the launch methods found (each tile's icon);
    None while they are not known."""
    default_agent = agents.launch_default(state.config.default_agent, snapshot.installed)
    rows: list[AccountRow] = []
    for agent in (kind for kind in agents.ALL if kind in snapshot.installed):
        for subscription in account_rules.of(state.accounts, agent):
            usage = snapshot.usage.get(subscription.id)
            if subscription.agent == AgentKind.CLAUDE:
                plan = snapshot.main_plan if subscription.is_main else None
            else:
                plan = usage.plan if usage is not None else None
            is_default = (
                default_agent == subscription.agent
                and subscription.id == account_rules.default_for(state.accounts, subscription.agent).id
            )
            configs = launch.configs_for(state.config.launch_configs, subscription.agent)
            config = launch.for_subscription(configs, subscription.id)
            config_name = config.name if config is not None else ""
            row = card_rows.account(subscription, plan, usage, is_default, texts, snapshot.now, show_agent)
            app = (
                methods_rules.find(
                    apps,
                    methods_rules.resolve(
                        apps,
                        methods_rules.for_subscription(
                            state.config.launch_methods, subscription.agent, subscription.id
                        ),
                    ),
                )
                if apps is not None
                else None
            )
            rows.append(
                dataclasses.replace(
                    row,
                    config_name=config_name,
                    config_tip=texts.format_with(texts.configuration_tip, config_name) if config_name else "",
                    launch_app=app,
                    launch_tip=texts.format_with(texts.launch_method_tip, texts.app_name(app))
                    if app is not None
                    else "",
                )
            )
    return rows


class TilesMixin(CardState):
    @property
    def accounts(self) -> tuple[AccountItem, ...]:
        """The subscription tiles: Claude's, then Codex's and Antigravity's."""
        return self._accounts

    @property
    def tile_rows(self) -> tuple[TileRowItem, ...]:
        """The tiles or icons in the rows they are drawn in (tile_layout); empty in the list mode."""
        return self._tile_rows

    @property
    def list_tiles(self) -> tuple[AccountItem, ...]:
        """The list mode's lines: the subscriptions the search keeps."""
        return self._list_tiles

    @property
    def tile_mode(self) -> TileMode:
        """One row of tiles, two rows of icons, or the list (more than sixteen subscriptions, or chosen)."""
        return self._tile_mode

    @property
    def show_tile_rows(self) -> bool:
        return self._tile_mode != TileMode.LIST

    @property
    def show_tile_list(self) -> bool:
        return self._tile_mode == TileMode.LIST

    @property
    def view_icon(self) -> str:
        """The view button under "+" shows the current view's icon (path data, design.icons)."""
        return icons.for_view(self._tile_mode)

    @property
    def hidden_tile_count(self) -> int:
        """How many subscriptions' tiles are hidden (config `tiles`): the view menu offers to show them."""
        return self._hidden_tile_count

    @property
    def all_tiles_hidden(self) -> bool:
        """Every tile is hidden: the tile area says how to bring them back."""
        return self._hidden_tile_count > 0 and not self._accounts

    @property
    def page_dots(self) -> tuple[PageDot, ...]:
        """The tiles' pages (more than four tiles): a dot each under them; empty with one page."""
        return self._page_dots

    @property
    def show_pager(self) -> bool:
        return len(self._page_dots) > 1

    @property
    def can_go_to_previous_page(self) -> bool:
        return self._tile_page > 0

    @property
    def can_go_to_next_page(self) -> bool:
        return self._tile_page < len(self._page_dots) - 1

    @property
    def tile_query(self) -> str:
        """The list's search box: the lines keep the subscriptions whose name, agent or plan hold every word."""
        return self._tile_query

    @tile_query.setter
    def tile_query(self, value: str) -> None:
        if self._set("tile_query", value):
            self._set("list_tiles", self._filter_tiles(self._accounts))

    @property
    def selected_tile(self) -> AccountRow | None:
        """The selected tile: "New agent" and the arrow's folders start its agent."""
        return next((item.row for item in self._accounts if item.is_selected), None)

    def previous_page(self) -> None:
        """The arrow before the dots."""
        self.go_to_page(self._tile_page - 1)

    def next_page(self) -> None:
        """The arrow after the dots."""
        self.go_to_page(self._tile_page + 1)

    def go_to_page(self, page: int) -> None:
        """A dot or an arrow under the tiles: that page (the selection stays)."""
        if page < 0 or page >= len(self._page_dots) or page == self._tile_page:
            return
        direction = 1 if page > self._tile_page else -1
        self._tile_page = page
        self._show_accounts([item.row for item in self._accounts])
        self.changed("can_go_to_previous_page", "can_go_to_next_page")
        self.page_turned.emit(direction)

    def show_add_menu(self) -> None:
        """ "+" next to the tiles: a menu of agents first (add_menu_requested)."""
        self.add_menu_requested.emit()

    def show_view_menu(self) -> None:
        """The view button under "+" (view_menu_requested)."""
        self.view_menu_requested.emit()

    def look_of(self, account_id: str) -> TileLook:
        """A tile's look as saved, for its menu."""
        return tile_looks.look_for(self._looks, account_id)

    def choose_view(self, view: TileMode) -> None:
        """The view menu: shows the subscriptions as `view` and saves the choice."""
        self._view = view
        self._show_accounts([item.row for item in self._accounts])
        self._actions.set_subscription_view(view)

    def hide_tile(self, account_id: str) -> None:
        """A tile's menu: hides the tile at once (the next refresh drops it from the card)."""
        self._actions.set_tile_look(
            self._machine_of(account_id), account_id, dataclasses.replace(self.look_of(account_id), hidden=True)
        )

    def set_tile_color(self, account_id: str, color: TileColor) -> None:
        """A tile's menu: its background."""
        self._actions.set_tile_look(
            self._machine_of(account_id), account_id, dataclasses.replace(self.look_of(account_id), color=color)
        )

    def show_all_tiles(self) -> None:
        """The view menu: every hidden tile back."""
        self._actions.show_all_tiles()

    def _machine_of(self, account_id: str) -> str | None:
        """The machine of the tile's subscription; None = this computer."""
        return next((item.row.machine_id for item in self._accounts if item.row.id == account_id), None)

    def _select_account(self, account_id: str) -> None:
        self._selected_account_id = account_id
        self._show_accounts([item.row for item in self._accounts])

    def _set_hidden_tile_count(self, value: int) -> None:
        if self._set("hidden_tile_count", value):
            self.changed("all_tiles_hidden")

    def _show_accounts(self, rows: Sequence[AccountRow]) -> None:
        """Keeps the selected tile across refreshes; without one (or when it is gone) the default tile, else the first.
        The tiles' page stays where it was turned to; it moves to the selected tile's page only when the selection or
        the view changes (a refresh never turns it back)."""
        selected = self._choose_selected(rows)
        selected_id = selected.id if selected is not None else None
        selection_moved = selected_id != self._selected_account_id
        self._selected_account_id = selected_id

        layout = tile_layout.layout_for(len(rows), self._view_for(len(rows)))
        as_icons = layout.mode == TileMode.TWO_ROWS
        items = tuple(
            AccountItem(
                row,
                row.id == selected_id,
                self._rows,
                self._t,
                icon=as_icons,
                tint=tile_looks.look_for(self._looks, row.id).color,
            )
            for row in rows
        )
        self._set("accounts", items)
        if selection_moved or layout.mode != self._tile_mode:
            self._tile_page = 0 if selected is None else layout.page_of(list(rows).index(selected))
        self._tile_page = layout.clamp_page(self._tile_page)
        self._set("tile_rows", tuple(TileRowItem(tiles) for tiles in layout.page_rows(self._accounts, self._tile_page)))
        dots = (
            tuple(PageDot(page, page == self._tile_page, self.go_to_page) for page in range(layout.page_count))
            if layout.page_count > 1
            else ()
        )
        if self._set("page_dots", dots):
            self.changed("show_pager", "can_go_to_previous_page", "can_go_to_next_page")
        self._set("list_tiles", self._filter_tiles(self._accounts) if layout.mode == TileMode.LIST else ())
        if self._set("tile_mode", layout.mode):
            self.changed("show_tile_rows", "show_tile_list", "view_icon")
        # The tile's launch configuration shows after the subscription (none: nothing).
        tip = self._default_folder if selected is None else f"{selected.launch_name} · {self._default_folder}"
        if self._set("new_agent_tip", tip):
            self.changed("new_agent_button_tip")
        if self._set("launch_name", selected.launch_name if selected is not None else ""):
            self.changed("has_launch_name")

    def _choose_selected(self, rows: Sequence[AccountRow]) -> AccountRow | None:
        kept = next((row for row in rows if row.id == self._selected_account_id), None)
        if kept is not None:
            return kept
        default = next((row for row in rows if row.is_default), None)
        return default if default is not None else (rows[0] if rows else None)

    def _view_for(self, count: int) -> TileMode:
        """The chosen view, else the one the number fits; when the number has just grown past a limit of that view,
        the next view once, saved as the choice (tile_layout.auto_switch)."""
        view = self._view if self._view is not None else tile_layout.default_view(count)
        if self._last_count is not None:
            switched = tile_layout.auto_switch(self._last_count, count, view)
            if switched is not None:
                view = switched
                self._view = switched
                self._actions.set_subscription_view(switched)
        self._last_count = count
        return view

    def _filter_tiles(self, tiles: Sequence[AccountItem]) -> tuple[AccountItem, ...]:
        return tuple(tile for tile in tiles if tile_layout.matches(tile.row, self._tile_query))
