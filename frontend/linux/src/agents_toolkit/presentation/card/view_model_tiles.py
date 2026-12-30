"""The card's subscription tiles: their rows, pages, views, list search and tile menus
(UI/Components/Card/ViewModels/CardViewModel.cs, the tiles' part)."""

from __future__ import annotations

import dataclasses
from collections.abc import Sequence

from agents_toolkit.design import icons
from agents_toolkit.domain import accounts as account_rules
from agents_toolkit.domain import agents, machine_views, sessions, tile_looks
from agents_toolkit.domain import launch as launch_rules
from agents_toolkit.domain import launch_methods as methods_rules
from agents_toolkit.presentation.card import card_rows, tile_layout
from agents_toolkit.presentation.card.items import AccountItem, PageDot, TileRowItem
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.card.settings_port import PublishedState
from agents_toolkit.presentation.card.view_model_state import CardState
from agents_toolkit.presentation.machines import machine_states
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    Account,
    AccountUsage,
    AgentKind,
    LaunchAppsSnapshot,
    Machine,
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
    machines: Sequence[Machine] = (),
) -> list[AccountRow]:
    """Every subscription of every agent installed on its machine (its executable found there), Claude's first, this
    computer's before a server's; an agent that is not installed shows none, whatever subscriptions it has. A main
    subscription that is not signed in yet shows too: "New agent" on it starts the agent, which asks for the sign-in. A
    subscription is the default when its agent is the default agent and it is that agent's default subscription. What a
    tile shows of a server's subscription comes from that server (its usage, plan and configurations). `apps`: the
    launch methods found (each tile's icon); None while they are not known. `machines`: the machines as last told (a
    server's tile names its machine and says when it cannot be reached)."""
    default_agent = agents.launch_default(state.config.default_agent, snapshot.installed)
    rows: list[AccountRow] = []
    for agent in agents.ALL:
        for subscription in account_rules.of(state.accounts, agent):
            if agent not in sessions.installed_on(snapshot, subscription.machine_id):
                continue
            usage = sessions.usage_for(snapshot, subscription)
            plan = _plan(subscription, usage, snapshot, texts)
            is_default = (
                default_agent == subscription.agent
                and subscription.key == account_rules.default_for(state.accounts, subscription.agent).key
            )
            configs = machine_views.launch_configs_of(
                state.config, state.servers, subscription.machine_id, subscription.agent
            )
            config = launch_rules.for_subscription(configs, subscription.id)
            config_name = config.name if config is not None else ""
            machine = next((item for item in machines if item.id == subscription.machine_id), None)
            row = card_rows.account(
                subscription,
                plan,
                usage,
                is_default,
                texts,
                snapshot.now,
                show_agent,
                machine.name if machine is not None else "",
            )
            available = subscription.is_local or machine_states.is_available(machine)
            app = (
                methods_rules.find(
                    apps,
                    methods_rules.resolve(
                        apps,
                        methods_rules.for_subscription(
                            state.config.launch_methods, subscription.agent, subscription.key
                        ),
                    ),
                )
                if apps is not None
                else None
            )
            rows.append(
                dataclasses.replace(
                    row,
                    sign_in_first=card_rows.signs_in_first(subscription, snapshot),
                    is_available=available,
                    unavailable_text=""
                    if available or machine is None
                    else machine_states.unavailable_text(machine, texts),
                    config_name=config_name,
                    config_tip=texts.format_with(texts.configuration_tip, config_name) if config_name else "",
                    launch_app=app,
                    launch_tip=texts.format_with(texts.launch_method_tip, texts.app_name(app))
                    if app is not None
                    else "",
                )
            )
    return rows


def _plan(subscription: Account, usage: AccountUsage | None, snapshot: SessionsSnapshot, texts: Texts) -> str | None:
    """A tile's plan: a Claude main one from its credentials, a Claude folder from its sign-in ("Not signed in" before
    one), a token none (the row says "token"), a Codex or Antigravity one as the agent reports it."""
    if subscription.agent != AgentKind.CLAUDE:
        return usage.plan if usage is not None else None
    if subscription.is_main:
        return sessions.main_plan_of(snapshot, subscription.machine_id)
    if not subscription.has_folder:
        return None
    signed_in = sessions.folder_plan_of(snapshot, subscription)
    if signed_in is None:
        return texts.not_signed_in
    return signed_in or None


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

    def look_of(self, key: str) -> TileLook:
        """A tile's look as saved, for its menu; `key` is the tile's subscription key (AccountRow.key)."""
        return tile_looks.look_for(self._looks, key)

    def choose_view(self, view: TileMode) -> None:
        """The view menu: shows the subscriptions as `view` and saves the choice."""
        self._view = view
        self._show_accounts([item.row for item in self._accounts])
        self._actions.set_subscription_view(view)

    def hide_tile(self, key: str) -> None:
        """A tile's menu: hides the tile at once (the next refresh drops it from the card)."""
        tile = self.tile_of(key)
        if tile is not None:
            self._actions.set_tile_look(tile.machine_id, tile.id, dataclasses.replace(self.look_of(key), hidden=True))

    def set_tile_color(self, key: str, color: TileColor) -> None:
        """A tile's menu: its background."""
        tile = self.tile_of(key)
        if tile is not None:
            self._actions.set_tile_look(tile.machine_id, tile.id, dataclasses.replace(self.look_of(key), color=color))

    def tile_of(self, key: str) -> AccountRow | None:
        """The tile of a subscription key (AccountRow.key); None when it is not on the card."""
        return next((item.row for item in self._accounts if item.row.key == key), None)

    def show_all_tiles(self) -> None:
        """The view menu: every hidden tile back."""
        self._actions.show_all_tiles()

    def _select_account(self, key: str) -> None:
        self._selected_key = key
        self._show_accounts([item.row for item in self._accounts])

    def _set_hidden_tile_count(self, value: int) -> None:
        if self._set("hidden_tile_count", value):
            self.changed("all_tiles_hidden")

    def _show_accounts(self, rows: Sequence[AccountRow]) -> None:
        """Keeps the selected tile across refreshes; without one (or when it is gone) the default tile, else the first.
        The tiles' page stays where it was turned to; it moves to the selected tile's page only when the selection or
        the view changes (a refresh never turns it back)."""
        selected = self._choose_selected(rows)
        selected_key = selected.key if selected is not None else None
        selection_moved = selected_key != self._selected_key
        self._selected_key = selected_key

        layout = tile_layout.layout_for(len(rows), self._view_for(len(rows)))
        as_icons = layout.mode == TileMode.TWO_ROWS
        items = tuple(
            AccountItem(
                row,
                row.key == selected_key,
                self._rows,
                self._t,
                icon=as_icons,
                tint=tile_looks.look_for(self._looks, row.key).color,
                progress=self._tile_progress(row),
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
        # The tile's launch configuration shows after the subscription (none: nothing); a server's that cannot be
        # reached says why instead.
        if selected is None:
            tip = self._default_folder
        elif selected.is_available:
            tip = f"{selected.launch_name} · {self._default_folder}"
        else:
            tip = selected.unavailable_text
        if self._set("new_agent_tip", tip):
            self.changed("new_agent_button_tip")
        if self._set("launch_name", selected.launch_name if selected is not None else ""):
            self.changed("has_launch_name")
        self._after_selection(selected)

    def _tile_progress(self, row: AccountRow) -> float | None:
        """A launch's first copy on its tile (view_model_machines); None here."""
        return None

    def _after_selection(self, selected: AccountRow | None) -> None:
        """What follows the selected tile besides the launch line (view_model_machines: "New agent" and its note)."""

    def _choose_selected(self, rows: Sequence[AccountRow]) -> AccountRow | None:
        kept = next((row for row in rows if row.key == self._selected_key), None)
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
