"""The card's menus (UI/Common/Shell/TrayController.cs: the menu requests, ShowCardMenuAsync, TileConfigMenu).

Each opens at the pointer, drawn by the app inside its window (the history window for its tabs, else the card); the
chosen command runs once the menu has closed.
"""

from __future__ import annotations

import logging
from collections.abc import Sequence
from typing import TYPE_CHECKING

from agents_tray.domain import history, launch
from agents_tray.presentation.card.view_model import CardViewModel
from agents_tray.presentation.menu import MenuEntry
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.shell import tray_menus
from agents_tray.presentation.shell.tray_menus import FolderMenuActions
from agents_tray.presentation.tasks import spawn
from agents_tray.presentation.texts import state_texts
from agents_tray.protocol.models import AgentKind, TileColor

if TYPE_CHECKING:
    from agents_tray.ui.controller import TrayController

_log = logging.getLogger(__name__)


class CardMenus:
    def __init__(self, controller: TrayController) -> None:
        self._controller = controller

    def connect(self, model: CardViewModel) -> None:
        model.add_menu_requested.connect(self._add_menu)
        model.view_menu_requested.connect(self._view_menu)
        model.folders_menu_requested.connect(self._folders_menu)
        model.tile_menu_requested.connect(self._tile_menu)
        model.config_menu_requested.connect(lambda account_id: self._show(self.tile_config(account_id)))
        model.search.tab_menu_requested.connect(self._history_tab_menu)

    def tile_config(self, account_id: str) -> tuple[MenuEntry, ...]:
        """A tile's "Configuration" entries: its own choice of its agent's configurations, saved at once."""
        controller = self._controller
        backend, model, actions = controller.backend, controller.model, controller.actions
        if backend is None or model is None or actions is None:
            return ()
        agent = next((item.row.agent for item in model.accounts if item.row.id == account_id), AgentKind.CLAUDE)
        configs = launch.configs_for(backend.state.config.launch_configs, agent)
        return tray_menus.tile_config(
            state_texts(backend.state),
            configs,
            account_id,
            lambda choice: actions.set_subscription_config(agent, account_id, choice),
            lambda: controller.panels.show_settings_page(SettingsPageId.CONFIGURATIONS),
        )

    def tile_launch(self, account_id: str) -> tuple[MenuEntry, ...] | None:
        """A tile's "Launch in" entries: its own launch method, saved at once; None while the apps are not known."""
        controller = self._controller
        backend, model, actions = controller.backend, controller.model, controller.actions
        if backend is None or model is None or actions is None or model.launch_apps is None:
            return None
        agent = next((item.row.agent for item in model.accounts if item.row.id == account_id), AgentKind.CLAUDE)
        return tray_menus.tile_launch(
            state_texts(backend.state),
            model.launch_apps,
            backend.state.config.launch_methods,
            agent,
            account_id,
            lambda choice: actions.set_subscription_launch(agent, account_id, choice),
            lambda: controller.panels.show_settings_page(SettingsPageId.METHOD),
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
        """The agents to add a subscription for."""
        controller = self._controller
        model, actions, last = controller.model, controller.actions, controller.last
        if model is None or actions is None:
            return
        installed = last.installed if last is not None else (AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY)
        signed_in = last.signed_in if last is not None else (AgentKind.CLAUDE,)
        self._show(
            tray_menus.add_subscription(
                installed, signed_in, model.start_add, controller.panels.show_add_folder, actions.sign_in
            )
        )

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

        menu = tray_menus.folders(
            backend.state.config,
            model.recent_folders,
            state_texts(backend.state),
            FolderMenuActions(
                lambda folder: actions.new_agent_on(tile, folder),
                choose,
                actions.pin_folder,
                choose_pin,
                self.tile_config(tile.id),
                self.tile_launch(tile.id),
            ),
        )
        self._show(menu)

    def _tile_menu(self, account_id: str) -> None:
        model = self._controller.model
        if model is None:
            return

        def background(color: TileColor) -> None:
            model.set_tile_color(account_id, color)

        self._show(
            tray_menus.tile(
                model.t,
                model.look_of(account_id),
                lambda: model.hide_tile(account_id),
                background,
                self._tile_settings,
                self.tile_config(account_id),
                self.tile_launch(account_id),
            )
        )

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
