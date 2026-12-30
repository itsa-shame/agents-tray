"""Runs the tray app (UI/Common/Shell/TrayController.cs): one card window (hidden until the tray icon is clicked), a
refresh every 10 s (3 s while an agent works or waits for the user, 2 s while the card is open), the tray icon and its
menu, theme changes, the exit.

The card's menus are in controller_menus.py, the history and settings windows in controller_panels.py, remote agents'
machines and windows in controller_machines.py.
"""

from __future__ import annotations

import contextlib
import logging
import time
from collections.abc import Sequence

from gi.repository import Gdk, GLib, Gtk

from agents_toolkit.design import palette
from agents_toolkit.design.tray_icon_state import TrayIconState
from agents_toolkit.domain import agents
from agents_toolkit.domain import sessions as session_rules
from agents_toolkit.paths import AppPaths
from agents_toolkit.presentation.card.card_scans import CardScans
from agents_toolkit.presentation.card.view_model import RECENT_FOLDER_COUNT, RECENT_SESSION_COUNT, CardViewModel
from agents_toolkit.presentation.settings.page_ids import TerminalSetting
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.presentation.shell import tray_menus
from agents_toolkit.presentation.shell.agent_actions import AgentActions
from agents_toolkit.presentation.shell.finished_turns import FinishedTurns
from agents_toolkit.presentation.shell.folder_mappings import FolderMappings
from agents_toolkit.presentation.shell.ports import Dialogs, PlatformActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.presentation.texts import state_texts
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions
from agents_toolkit.protocol.models import AgentKind, HotkeyAction, SessionsSnapshot, SessionStatus
from agents_toolkit.protocol.rpc import BackendError
from agents_toolkit.startup import StartupOptions
from agents_toolkit.ui.card.page import CardPage
from agents_toolkit.ui.controller_launch import LaunchMethodsLink
from agents_toolkit.ui.controller_machines import MachinesLink
from agents_toolkit.ui.controller_memory import MemoryBrowserLink
from agents_toolkit.ui.controller_menus import CardMenus
from agents_toolkit.ui.controller_panels import Panels
from agents_toolkit.ui.dialogs import AdwDialogs
from agents_toolkit.ui.history_rows import recent_row_view
from agents_toolkit.ui.menu_layer import MenuLayer
from agents_toolkit.ui.shell import LinuxShell
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.tip_layer import TipLayer
from agents_toolkit.ui.tray_icon_player import TrayIconPlayer

_log = logging.getLogger(__name__)

OPEN_REFRESH = 2
CLOSED_REFRESH = 10
ACTIVE_REFRESH = 3
"""While an agent works or waits: the tray icon shows a question soon after it was asked."""
REOPEN_GUARD = 0.4
"""A click on the icon first takes the focus from the card, which hides it; that click must not reopen it."""
STARTUP_SHOW_DELAY = 500
"""Milliseconds: --show waits for the new window's first activation and deactivation to pass."""
SHUTDOWN_WAIT = 1.0
"""How long the tray's exit waits for the backend to confirm its own."""
TRAY_MENU_FOLDERS = 8
"""The recent folders the tray menu offers."""


def backend_options(shell: LinuxShell, paths: AppPaths) -> BackendClientOptions:
    """The backend in the data folder's `backend` folder, started beside the CLI and told where the CLI is
    (UI/Common/Hosting/AppServices.cs)."""
    return BackendClientOptions(
        instance_dir=paths.backend_dir,
        client_name="agents-toolkit",
        executable=shell.backend_path,
        arguments=("--cli", str(shell.cli_path)),
    )


class _Hold(contextlib.AbstractContextManager[None]):
    def __init__(self, controller: TrayController) -> None:
        self._controller = controller

    def __enter__(self) -> None:
        self._controller.change_holds(1)

    def __exit__(self, *_exc: object) -> None:
        self._controller.change_holds(-1)


class TrayController:
    def __init__(
        self,
        application: Gtk.Application,
        shell: LinuxShell,
        theme: Theme,
        options: StartupOptions,
        paths: AppPaths,
        dialogs: Dialogs | None = None,
        platform: PlatformActions | None = None,
    ) -> None:
        """dialogs / platform: what AgentActions asks and drives in place of the libadwaita alerts and the shell (a
        test build's engine, which answers them itself)."""
        self.application = application
        self.shell = shell
        self.theme = theme
        self.options = options
        self._paths = paths
        self._platform: PlatformActions = platform if platform is not None else shell
        self.backend: RemoteBackend | None = None
        self.last: SessionsSnapshot | None = None
        self.card_visible = False
        self._icon = TrayIconPlayer(shell.update_tray)
        self._finished = FinishedTurns()
        self._hidden_at = 0.0
        self._scans = CardScans(self._scan)
        self._exiting = False
        self._timer = 0
        self._refresh_every = 0
        self._holds = 0
        self.dialogs: Dialogs = dialogs if dialogs is not None else AdwDialogs()
        self.actions: AgentActions | None = None
        self.model: CardViewModel | None = None
        self.page: CardPage | None = None
        self.menus = MenuLayer(theme)
        self.tips = TipLayer(theme)
        self.panels = Panels(self)
        self.card_menus = CardMenus(self)
        self.machines = MachinesLink(self)
        self.memory = MemoryBrowserLink(self)
        self._launch: LaunchMethodsLink | None = None
        self.folders: FolderMappings | None = None
        shell.card.connect("notify::is-active", self._on_active_changed)
        keys = Gtk.EventControllerKey()
        keys.connect("key-pressed", self._on_card_key)
        shell.card.add_controller(keys)

    async def start(self) -> bool:
        """Connects to the backend (starting it), builds the card, shows the tray icon; False without a backend."""
        try:
            self.backend = await RemoteBackend.connect(backend_options(self.shell, self._paths))
        except BackendError as error:
            _log.error("backend: could not connect: %s", error.message)
            return False
        backend = self.backend
        texts = state_texts(backend.state)
        actions = AgentActions(self._platform, backend, self, self.dialogs, self._installed_agents)
        self.actions = actions
        backend.script_failed.connect(actions.tell_script_failure)
        settings = SettingsViewModel(actions, texts, TerminalSetting.EMULATOR, False, self._close_settings)
        self.panels.set_settings_model(settings)
        model = CardViewModel(actions, texts, False, False, settings, False)
        self.model = model
        page = CardPage(self.theme, model, lambda item: recent_row_view(self.theme, item, self.tips))
        self.page = page
        # The tips under the menus, as the MAUI card's layers.
        self.tips.attach(page)
        self.menus.attach(page)
        page.set_tips(self.tips)
        self.shell.card.set_content(page)
        self.card_menus.connect(model)
        self._launch = LaunchMethodsLink(
            backend, actions, settings, model, lambda: self.last, self.panels.show_settings_page
        )
        self.panels.connect(model)
        folders = FolderMappings(backend)
        self.folders = folders
        folders.changed.connect(self._on_folders_changed)
        # The shared memory's store: a download's progress, a start, a stop, a failure (Settings › Memory).
        backend.memory_changed.connect(settings.show_memory)
        backend.toolkit_changed.connect(settings.show_toolkit)
        self.machines.start()
        self.memory.start()
        backend.state.changed.connect(self._on_state_changed)
        self.shell.tray_activated.connect(self._toggle_card)
        self.shell.tray_menu_requested.connect(self._tray_menu_soon)
        self.shell.theme_changed.connect(self._apply_theme)
        self.shell.panel_window_dismissed.connect(self.panels.dismissed)
        self.shell.start_tray()
        self._update_tray_icon(force=True)
        self.adjust_refresh()
        spawn(self._refresh(), _log, "refresh")
        self._launch.refresh()
        folders.reload()
        _log.info("started on Linux")
        if self.options.show_card:
            GLib.timeout_add(STARTUP_SHOW_DELAY, self._show_once)
        return True

    # The card.

    def show_card(self) -> None:
        if self.page is None or self.model is None:
            return
        self.card_visible = True
        # Before the size: the order of the sections follows the tray's side of the screen, which may have changed.
        self.model.direction = self.shell.card.direction()
        self.page.fit(self.shell.card.max_height())
        self.shell.show_card()
        self.adjust_refresh()
        spawn(self._refresh(), _log, "refresh")
        if self._launch is not None:
            self._launch.refresh()

    def hide_card(self, reopen_guard: bool = True) -> None:
        """reopen_guard: a click on the icon right after does not reopen it (REOPEN_GUARD); False for a card hidden
        for a window of the app's own (Add subscription), which a click on the icon may reopen at once."""
        if not self.card_visible:
            return
        self.card_visible = False
        if reopen_guard:
            self._hidden_at = time.monotonic()
        self.menus.dismiss()
        self.shell.hide_card()
        self.adjust_refresh()

    def resize_soon(self) -> None:
        def resize() -> bool:
            if self.card_visible and self.page is not None:
                self.page.fit(self.shell.card.max_height())
                self.shell.card.resize_card()
            return GLib.SOURCE_REMOVE

        GLib.idle_add(resize)

    @property
    def icon_state(self) -> TrayIconState | None:
        """What the tray icon shows now; None before it is drawn."""
        return self._icon.shown

    def on_hotkey(self, action: HotkeyAction) -> None:
        """A global shortcut's action (TrayController.Settings.cs, OnHotkey). Wayland has none of its own; a test
        build's engine presses them."""
        if action is HotkeyAction.TOGGLE_CARD:
            self._toggle_card()
        elif action is HotkeyAction.NEW_AGENT:
            if self.model is not None:
                self.model.new_agent()
        elif self.model is not None:
            # The history: brought forward when it is open, else opened.
            if self.model.search_in_card:
                self.show_card()
            if self.model.searching and self.panels.history_window is not None:
                self.panels.history_window.present()
                self.hide_card()
            else:
                self.model.open_search()

    def dismiss_card(self) -> None:
        """Esc in the card: an open menu backs out first, then the card hides."""
        if self.menus.back():
            return
        self.hide_card()

    # CardHost (presentation.shell.ports): where actions show their questions and errors.

    @property
    def picker_owner(self) -> object | None:
        """A picker belongs to the Add machine window while it is the active one (its key file), else to the settings
        window while it is open, else to the card."""
        if self.machines.add_window_active:
            return self.machines.add_window
        return self.panels.settings_window or self.shell.card

    def dialog_owner(self) -> object:
        if self.memory.active_window is not None:
            return self.memory.active_window
        if self.panels.settings_active and self.panels.settings_window is not None:
            return self.panels.settings_window
        if not self.card_visible:
            self.show_card()
        return self.shell.card

    def hold_open(self) -> contextlib.AbstractContextManager[None]:
        """While a dialog or picker is open, losing focus must not hide the card."""
        return _Hold(self)

    def change_holds(self, delta: int) -> None:
        self._holds += delta

    # The exit.

    def exit_soon(self) -> None:
        spawn(self.exit(), _log, "exit")

    async def exit(self) -> None:
        if self._exiting:
            return
        self._exiting = True
        _log.info("exit")
        if self._timer:
            GLib.source_remove(self._timer)
            self._timer = 0
        self._icon.stop()
        self.shell.stop_tray()
        # The backend goes with the tray (it would end by itself a few seconds after its last client).
        if self.backend is not None:
            await self.backend.shutdown(SHUTDOWN_WAIT)
        self.application.quit()

    # Inside.

    def installed_agents(self) -> Sequence[AgentKind]:
        """The agents the last scan found here (every agent until the first scan)."""
        return self.last.installed if self.last is not None else agents.ALL

    def _installed_agents(self) -> Sequence[AgentKind]:
        return self.installed_agents()

    def _close_settings(self) -> None:
        if self.model is not None:
            self.model.close_settings()

    def _show_once(self) -> bool:
        self.show_card()
        return GLib.SOURCE_REMOVE

    def _toggle_card(self) -> None:
        if self.card_visible:
            self.hide_card()
        elif time.monotonic() - self._hidden_at > REOPEN_GUARD:
            self.show_card()

    def _on_active_changed(self, window: Gtk.Window, _param: object) -> None:
        if not window.is_active() and self.card_visible and self._holds == 0:
            _log.info("card: hidden, it lost the focus")
            self.hide_card()

    def _on_card_key(self, _keys: Gtk.EventControllerKey, keyval: int, _code: int, _state: Gdk.ModifierType) -> bool:
        if keyval != Gdk.KEY_Escape:
            return False
        self.dismiss_card()
        return True

    def adjust_refresh(self) -> None:
        """Scans every OPEN_REFRESH while the card or the Add subscription window is open (the window waits for an
        install, a sign-in, a server connecting), every ACTIVE_REFRESH while an agent works or waits for the user, else
        every CLOSED_REFRESH. A new interval counts from now."""
        if self.card_visible or self.machines.subscription_window is not None:
            seconds = OPEN_REFRESH
        else:
            sessions = self.last.sessions if self.last is not None else ()
            busy = any(active.status in (SessionStatus.BUSY, SessionStatus.WAITING) for active in sessions)
            seconds = ACTIVE_REFRESH if busy else CLOSED_REFRESH
        if seconds != self._refresh_every:
            self._set_refresh_interval(seconds)

    def _set_refresh_interval(self, seconds: int) -> None:
        if self._exiting:
            return
        self._refresh_every = seconds
        if self._timer:
            GLib.source_remove(self._timer)

        def tick() -> bool:
            spawn(self._scans.tick(), _log, "refresh")
            return GLib.SOURCE_CONTINUE

        self._timer = GLib.timeout_add_seconds(seconds, tick)

    def _on_state_changed(self) -> None:
        """The settings or subscriptions changed: the card and the tray show them."""
        if self.backend is not None and self.model is not None and self.last is not None:
            self.model.apply(self.last, self.backend.state)
        self._update_tray_icon(force=True)
        self.panels.rename()
        self.machines.retext()
        self.memory.retext()
        spawn(self._refresh(), _log, "refresh")

    def _on_folders_changed(self) -> None:
        """A folder mapping changed: the server sessions' rows show how their files stand now."""
        if self.backend is None or self.model is None or self.folders is None:
            return
        self.model.folder_mappings = self.folders.folders
        if self.last is not None:
            self.model.apply(self.last, self.backend.state)

    def refresh_now(self) -> None:
        """A scan before the timer's next one (a server just connected: its agents and subscriptions)."""
        spawn(self._refresh(), _log, "refresh")

    async def _refresh(self) -> None:
        """A scan for a change: now, or right after the one that runs (CardScans)."""
        await self._scans.request()

    async def _scan(self) -> None:
        if self._exiting or self.backend is None or self.model is None:
            return
        try:
            query = session_rules.sessions_query(self.card_visible, RECENT_SESSION_COUNT, RECENT_FOLDER_COUNT)
            self.last = await self.backend.sessions.scan(query)
            self._finished = self._finished.next(self.last.sessions, seen=self.card_visible)
            self.model.apply(self.last, self.backend.state)
            self.machines.show_facts()
            self._update_tray_icon(force=False)
            self.adjust_refresh()
            self.resize_soon()
        except BackendError as error:
            _log.error("refresh failed: %s", error.message)

    def _update_tray_icon(self, force: bool) -> None:
        if self.backend is None:
            return
        sessions = self.last.sessions if self.last is not None else ()
        info = self.theme.info
        accent = palette.shade(self.theme.colors.accent_base, -0.10 if info.light_panel else 0.40)
        facts = TrayIconState(
            self.shell.tray_icon_format.size,
            len(sessions),
            sum(1 for active in sessions if session_rules.working(active)),
            info.light_panel,
            accent,
            self.shell.tray_icon_format.template,
            waiting=sum(1 for active in sessions if active.status == SessionStatus.WAITING),
            finished=self._finished.count,
        )
        texts = state_texts(self.backend.state)
        tooltip = texts.tooltip(facts.sessions, facts.working, facts.waiting, facts.finished)
        self._icon.show(facts, tooltip, motion=info.animations, force=force)

    def _tray_menu_soon(self) -> None:
        spawn(self._show_tray_menu(), _log, "tray menu")

    async def _show_tray_menu(self) -> None:
        """The tray menu with the folders Claude Code was used in last, read when it opens."""
        if self.backend is None or self.actions is None:
            return
        try:
            folders = await self.backend.sessions.recent_folders(TRAY_MENU_FOLDERS)
        except BackendError as error:
            _log.error("tray menu: could not read the recent folders: %s", error.message)
            folders = ()
        installed = self.last.installed if self.last is not None else (AgentKind.CLAUDE,)
        open_card = self.show_card if self.shell.tray_menu_opens_card else None
        self.shell.show_tray_menu(
            tray_menus.build(
                self.backend.state,
                folders,
                installed,
                self.actions,
                self.machines.open_add_subscription,
                self.panels.show_settings,
                self.exit_soon,
                open_card,
            )
        )

    def _apply_theme(self) -> None:
        self.theme.apply(self.shell.read_theme())
        self._update_tray_icon(force=True)
