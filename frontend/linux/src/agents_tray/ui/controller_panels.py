"""The history and the settings in windows of their own (UI/Common/Shell/TrayController.History.cs,
TrayController.Settings.cs).

Opening one hides the card; Esc backs out of a menu or an editor first, then closes the window; the window's close
button closes it as Esc does. The history is read from the backend each time it opens.
"""

from __future__ import annotations

import logging
from datetime import UTC, datetime
from typing import TYPE_CHECKING

from gi.repository import Adw

from agents_tray.presentation.card.view_model import CardViewModel
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.tasks import spawn
from agents_tray.presentation.texts import state_texts
from agents_tray.protocol.models import AgentKind
from agents_tray.protocol.rpc import BackendError
from agents_tray.ui.history_view import HistoryPage
from agents_tray.ui.panel_window import PanelWindow
from agents_tray.ui.settings.view import SettingsView

if TYPE_CHECKING:
    from agents_tray.presentation.settings.view_model import SettingsViewModel
    from agents_tray.ui.controller import TrayController

_log = logging.getLogger(__name__)

HISTORY_SESSIONS = 500
HISTORY_SIZE = (720, 600)
SETTINGS_SIZE = (800, 560)


class Panels:
    def __init__(self, controller: TrayController) -> None:
        self._controller = controller
        self.settings_window: PanelWindow | None = None
        self.settings_view: SettingsView | None = None
        self.settings_active = False
        self.history_window: PanelWindow | None = None
        self.history_page: HistoryPage | None = None
        self._history_request = 0
        self._settings_model: SettingsViewModel | None = None

    def connect(self, model: CardViewModel) -> None:
        model.searching_changed.connect(self._on_searching_changed)
        model.search_shown_again.connect(self._open_history)
        model.settings_open_changed.connect(self._on_settings_open_changed)
        model.settings_requested.connect(self.show_settings)
        model.installations_requested.connect(lambda: self.show_settings_page(SettingsPageId.VERSIONS))

    def set_settings_model(self, settings: SettingsViewModel) -> None:
        self._settings_model = settings

    @property
    def settings_model(self) -> SettingsViewModel | None:
        return self._settings_model

    def dismissed(self, window: object) -> None:
        """Esc in a panel window (the shell's event; each window also reports its own)."""
        if window is self.settings_window:
            self._settings_escape()
        elif window is self.history_window:
            self._history_escape()

    def rename(self) -> None:
        """A language change renames the open windows."""
        backend = self._controller.backend
        if backend is None:
            return
        texts = state_texts(backend.state)
        if self.settings_window is not None:
            self.settings_window.rename(texts.settings)
        if self.history_window is not None:
            self.history_window.rename(texts.search_sessions)

    # The settings.

    def show_settings(self) -> None:
        model = self._controller.model
        if model is None:
            return
        if model.settings_open and self.settings_window is not None:
            self.settings_window.present()
            self._controller.hide_card()
            return
        model.open_settings()

    def show_settings_page(self, page: SettingsPageId, machine_id: str | None = None) -> None:
        """The settings on `page`; with a machine, the Subscriptions or Installations page shows it, the Machines page
        selects it."""
        self.show_settings()
        if self._settings_model is not None:
            self._settings_model.show_page(page, machine_id)

    def show_methods_of(self, agent: AgentKind, account_id: str) -> None:
        """A tile's "Edit launch methods…": the Method page on that subscription."""
        self.show_settings_page(SettingsPageId.METHOD)
        if self._settings_model is not None:
            self._settings_model.show_methods_of(agent, account_id)

    def show_add_folder(self, agent: AgentKind) -> None:
        """A Codex or Antigravity subscription's form lives in the settings (agents page)."""
        self.show_settings()
        if self._settings_model is not None:
            self._settings_model.begin_add_folder(agent)

    def _on_settings_open_changed(self) -> None:
        model = self._controller.model
        if model is None:
            return
        if model.settings_open:
            self._open_settings_window()
        else:
            self._close_settings_window()

    def _open_settings_window(self) -> None:
        controller = self._controller
        if self.settings_window is not None:
            self.settings_window.present()
            controller.hide_card()
            return
        if controller.backend is None or self._settings_model is None:
            return
        view = SettingsView(controller.theme, self._settings_model)
        texts = state_texts(controller.backend.state)
        window = PanelWindow(controller.application, texts.settings, "settings", SETTINGS_SIZE, view)
        window.dismissed.connect(self._settings_escape)
        window.connect("notify::is-active", self._on_settings_active)
        window.connect("close-request", self._on_settings_close)
        self.settings_window = window
        self.settings_view = view
        window.present()
        view.focus_query()
        controller.hide_card()

    def _on_settings_active(self, window: Adw.Window, _param: object) -> None:
        self.settings_active = window.is_active()

    def _on_settings_close(self, _window: Adw.Window) -> bool:
        """The close button: the window goes, the settings close (their draft is dropped)."""
        if self.settings_view is not None:
            self.settings_view.release()
        self.settings_window = None
        self.settings_view = None
        self.settings_active = False
        model = self._controller.model
        if model is not None and model.settings_open:
            model.close_settings()
        return False

    def _close_settings_window(self) -> None:
        window = self.settings_window
        if window is None:
            return
        if self.settings_view is not None:
            self.settings_view.release()
        self.settings_window = None
        self.settings_view = None
        self.settings_active = False
        window.destroy()

    def _settings_escape(self) -> None:
        model = self._controller.model
        if model is None or self._settings_model is None:
            return
        if self.settings_view is not None and self.settings_view.dismiss_popup():
            return
        if not self._settings_model.cancel_editing():
            model.close_settings()

    # The history.

    def _on_searching_changed(self) -> None:
        model = self._controller.model
        if model is None:
            return
        if model.searching:
            self._open_history()
            spawn(self._load_history(), _log, "session history")
        else:
            self._close_history()

    def _open_history(self) -> None:
        controller = self._controller
        if self.history_window is not None:
            self.history_window.present()
            controller.hide_card()
            return
        if controller.backend is None or controller.model is None:
            return
        page = HistoryPage(controller.theme, controller.model.search)
        texts = state_texts(controller.backend.state)
        window = PanelWindow(controller.application, texts.search_sessions, "history", HISTORY_SIZE, page)
        window.dismissed.connect(self._history_escape)
        window.connect("close-request", self._on_history_close)
        self.history_window = window
        self.history_page = page
        window.present()
        page.focus_query()
        controller.hide_card()

    def _on_history_close(self, _window: Adw.Window) -> bool:
        self.history_window = None
        self.history_page = None
        model = self._controller.model
        if model is not None and model.searching:
            model.close_search()
        return False

    def _close_history(self) -> None:
        window = self.history_window
        if window is None:
            return
        self.history_window = None
        self.history_page = None
        window.destroy()

    def _history_escape(self) -> None:
        model = self._controller.model
        if self.history_page is not None and self.history_page.menus.back():
            return
        if model is not None:
            model.close_search()

    async def _load_history(self) -> None:
        controller = self._controller
        backend, model = controller.backend, controller.model
        if backend is None or model is None:
            return
        self._history_request += 1
        request = self._history_request
        last = controller.last
        exclude = tuple(session.session_id for session in last.sessions) if last is not None else ()
        show_agent = len(last.installed) > 1 if last is not None else False
        texts = state_texts(backend.state)
        try:
            sessions = await backend.sessions.history(exclude, HISTORY_SESSIONS)
            if request == self._history_request and model.searching:
                model.search.load(sessions, texts, datetime.now(UTC), show_agent)
        except BackendError as error:
            _log.error("session history failed: %s", error.message)
            if request == self._history_request:
                model.search.fail(texts.read_error)
