"""The card's menus (UI/Common/Shell/TrayController.cs: the menu requests, ShowCardMenuAsync, TileConfigMenu).

Each opens at the pointer, drawn by the app inside its window (the history window for its tabs, else the card); the
chosen command runs once the menu has closed.
"""

from __future__ import annotations

import logging
from collections.abc import Callable, Sequence
from functools import partial
from typing import TYPE_CHECKING

from agents_toolkit.domain import browsers, hidden_folders, history, machine_views
from agents_toolkit.presentation.card.view_model import CardViewModel
from agents_toolkit.presentation.menu import MenuEntry
from agents_toolkit.presentation.menus.folder_menu import FolderMenu
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.shell import tray_menus
from agents_toolkit.presentation.shell.tray_menus import FolderMenuActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.presentation.texts import state_texts
from agents_toolkit.protocol.models import TileColor

if TYPE_CHECKING:
    from agents_toolkit.ui.controller import TrayController

_log = logging.getLogger(__name__)


class CardMenus:
    def __init__(self, controller: TrayController) -> None:
        self._controller = controller

    def connect(self, model: CardViewModel) -> None:
        model.add_menu_requested.connect(self._add_menu)
        model.view_menu_requested.connect(self._view_menu)
        model.folders_menu_requested.connect(self._folders_menu)
        model.tile_menu_requested.connect(self._tile_menu)
        model.config_menu_requested.connect(lambda key: self._show(self.tile_config(key)))
        model.search.tab_menu_requested.connect(self._history_tab_menu)

    def tile_config(self, key: str) -> tuple[MenuEntry, ...]:
        """A tile's "Configuration" entries: its own choice of its agent's configurations (a server's subscription among
        the server's), saved at once; `key` is the tile's subscription key."""
        controller = self._controller
        backend, model, actions = controller.backend, controller.model, controller.actions
        tile = model.tile_of(key) if model is not None else None
        if backend is None or actions is None or tile is None:
            return ()
        state = backend.state
        configs = machine_views.launch_configs_of(state.config, state.servers, tile.machine_id, tile.agent)
        return tray_menus.tile_config(
            state_texts(state),
            configs,
            tile.id,
            lambda choice: actions.set_subscription_config(tile.agent, tile.id, choice, tile.machine_id),
            lambda: controller.panels.show_settings_page(SettingsPageId.CONFIGURATIONS),
        )

    def tile_launch(self, key: str) -> tuple[MenuEntry, ...] | None:
        """A tile's "Launch in" entries: its own launch method (by its key), saved at once; None while the apps are
        not known."""
        controller = self._controller
        backend, model, actions = controller.backend, controller.model, controller.actions
        tile = model.tile_of(key) if model is not None else None
        if backend is None or model is None or actions is None or model.launch_apps is None or tile is None:
            return None
        return tray_menus.tile_launch(
            state_texts(backend.state),
            model.launch_apps,
            backend.state.config.launch_methods,
            tile.agent,
            tile.key,
            lambda choice: actions.set_subscription_launch(tile.agent, tile.id, choice, tile.machine_id),
            lambda: controller.panels.show_methods_of(tile.agent, tile.key),
        )

    def _show(self, menu: Sequence[MenuEntry], in_history: bool = False) -> None:
        spawn(self._show_async(menu, in_history), _log, "card menu")

    async def _show_async(self, menu: Sequence[MenuEntry], in_history: bool) -> None:
        page = self._controller.panels.history_page
        host = page.menus if in_history and page is not None else self._controller.menus
        chosen = await host.show(tuple(menu))
        if chosen is not None:
            chosen.run()

    def _add_menu(self) -> None:
        """The agents to add a subscription for: each opens the Add subscription window for it."""
        self._show(tray_menus.add_subscription(self._controller.machines.open_add_subscription))

    def _view_menu(self) -> None:
        model = self._controller.model
        if model is None:
            return
        self._show(
            tray_menus.subscription_views(
                model.t,
                model.tile_mode,
                model.choose_view,
                model.hidden_tile_count,
                model.show_all_tiles,
                self._tile_settings,
            )
        )

    def _folders_menu(self) -> None:
        """The arrow next to "New agent": the folders to start the selected tile's agent in."""
        controller = self._controller
        backend, model, actions = controller.backend, controller.model, controller.actions
        if backend is None or model is None or actions is None or model.selected_tile is None:
            return
        tile = model.selected_tile

        def choose() -> None:
            spawn(actions.choose_folder_for(tile), _log, "choose folder")

        def choose_pin() -> None:
            spawn(actions.choose_pinned_folder(), _log, "choose pinned folder")

        def hide(folder: str) -> None:
            state = controller.backend
            if state is not None:
                actions.set_hidden_folders(hidden_folders.hide(state.state.config.hidden_folders, folder))

        menu = tray_menus.folder_menu(
            backend.state.config,
            model.recent_folders,
            state_texts(backend.state),
            FolderMenuActions(
                lambda folder: actions.new_agent_on(tile, folder),
                choose,
                actions.pin_folder,
                choose_pin,
                self.tile_config(tile.key),
                self.tile_launch(tile.key),
            ),
            hide,
        )
        spawn(self._show_folders_async(menu), _log, "folder menu")

    async def _show_folders_async(self, menu: FolderMenu) -> None:
        chosen = await self._controller.menus.show_folders(menu)
        if chosen is not None:
            chosen.run()

    def _tile_menu(self, key: str) -> None:
        model = self._controller.model
        if model is None:
            return

        def background(color: TileColor) -> None:
            model.set_tile_color(key, color)

        self._show(
            tray_menus.tile(
                model.t,
                model.look_of(key),
                lambda: model.hide_tile(key),
                background,
                self._tile_settings,
                self.tile_config(key),
                self.tile_launch(key),
                self._open_browser_of(key),
            )
        )

    def _open_browser_of(self, key: str) -> Callable[[], None] | None:
        """A tile's "Open browser": the tile's subscription has a browser profile; None otherwise."""
        controller = self._controller
        backend, actions = controller.backend, controller.actions
        if backend is None or actions is None:
            return None
        profile = browsers.profile_for(backend.state.config.browsers, key)
        return None if profile is None else partial(actions.open_browser, profile)

    def _history_tab_menu(self, folder: str) -> None:
        controller = self._controller
        backend, model, actions = controller.backend, controller.model, controller.actions
        if backend is None or model is None or actions is None:
            return

        def toggle_pin() -> None:
            folders = backend.state.config.history
            actions.set_history_folders(
                history.unpin(folders, folder) if history.is_pinned(folders, folder) else history.pin(folders, folder)
            )

        def hide() -> None:
            actions.set_history_folders(history.hide(backend.state.config.history, folder))

        menu = tray_menus.history_tab(
            model.t,
            model.search.is_pinned(folder),
            toggle_pin,
            hide,
            lambda: controller.panels.show_settings_page(SettingsPageId.HISTORY),
        )
        self._show(menu, in_history=True)

    def _tile_settings(self) -> None:
        """ "Tile settings…" in the view menu and a tile's menu: the settings on their tiles page."""
        self._controller.panels.show_settings_page(SettingsPageId.TILES)
