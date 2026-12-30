"""The memory browser in a window of its own (`memory-browser`; docs/memory-browser/PLAN.md; the Windows client's
Common/Shell/TrayController.Memory.cs), opened from Settings › Agents › Memory: one at a time, beside the settings,
which may be closed meanwhile. The pages are read when it opens and again whenever it gets the focus."""

from __future__ import annotations

import logging
from typing import TYPE_CHECKING

from gi.repository import Adw

from agents_toolkit.presentation.memory.browser_view_model import MemoryBrowserViewModel
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.presentation.texts import state_texts
from agents_toolkit.ui.memory_browser_view import WINDOW_SIZE, MemoryBrowserView
from agents_toolkit.ui.panel_window import PanelWindow

if TYPE_CHECKING:
    from agents_toolkit.ui.controller import TrayController

_log = logging.getLogger(__name__)


class MemoryBrowserLink:
    def __init__(self, controller: TrayController) -> None:
        self._controller = controller
        self._window: PanelWindow | None = None
        self._model: MemoryBrowserViewModel | None = None
        self._view: MemoryBrowserView | None = None

    def start(self) -> None:
        """Hooks the Memory page's button."""
        if self._controller.actions is not None:
            self._controller.actions.open_memory_browser_window = self.open

    @property
    def window(self) -> PanelWindow | None:
        return self._window

    @property
    def active_window(self) -> PanelWindow | None:
        """The browser while it is the active window: a question about an edit goes over it."""
        return self._window if self._window is not None and self._window.is_active() else None

    def open(self) -> None:
        controller = self._controller
        if self._window is not None:
            self._window.present()
            return
        if controller.actions is None or controller.backend is None:
            return
        texts = state_texts(controller.backend.state)
        model = MemoryBrowserViewModel(controller.actions, texts)
        view = MemoryBrowserView(model)
        window = PanelWindow(controller.application, texts.memory_browser_title, "memory-browser", WINDOW_SIZE, view)
        window.dismissed.connect(self._on_escape)
        window.connect("close-request", self._on_close)
        window.connect("notify::is-active", self._on_active)
        self._window, self._model, self._view = window, model, view
        model.refresh()
        window.present()
        view.focus_query()

    def retext(self) -> None:
        """The language or a subscription's name changed: the open browser words its pages anew."""
        backend = self._controller.backend
        if self._model is None or self._window is None or backend is None:
            return
        texts = state_texts(backend.state)
        self._model.show_texts(texts)
        self._window.rename(texts.memory_browser_title)

    def _on_active(self, window: Adw.Window, _param: object) -> None:
        if window.is_active() and self._model is not None:
            self._model.refresh()

    def _on_escape(self) -> None:
        """Esc leaves the edit first, then the window; it never drops an edit unasked."""
        if self._model is not None and self._model.open.is_editing:
            spawn(self._leave_edit(), _log, "memory: leaving an edit")
        else:
            self._close()

    def _on_close(self, _window: Adw.Window) -> bool:
        """The close button; True keeps the window while the user is asked about the edit."""
        if self._model is not None and self._model.open.has_changes:
            spawn(self._close_asked(), _log, "memory: closing the browser")
            return True
        self._forget()
        return False

    async def _leave_edit(self) -> None:
        model = self._model
        if model is not None and await model.may_leave():
            model.open.end_edit()

    async def _close_asked(self) -> None:
        model = self._model
        if model is not None and await model.may_leave():
            self._close()

    def _close(self) -> None:
        window = self._window
        self._forget()
        if window is not None:
            window.destroy()

    def _forget(self) -> None:
        if self._view is not None:
            self._view.release()
        self._window = None
        self._model = None
        self._view = None
