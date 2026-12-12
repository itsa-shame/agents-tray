"""Remote agents' windows and data (the Windows client's Common/Shell/TrayController.Machines.cs;
docs/remote-agents/ui.md): the machines from `machines.list` and `machines.changed` (the card's tiles and sessions, the
settings), the runs' progress, and the windows of their own — Add machine (`add-machine`), Clean (`clean-machine`) and a
folder's review (`folder-review`), each a panel window GNOME centres.

A run in progress keeps its window on Esc (it goes on in the backend if the window is closed by its ×); closing Add
machine ends its setup session and empties the password box.
"""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Sequence
from typing import TYPE_CHECKING

from gi.repository import Adw, GLib, Gtk

from agents_tray.presentation.folders.review_view_model import FolderReviewViewModel
from agents_tray.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_tray.presentation.machines.clean_view_model import CleanMachineViewModel
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.tasks import spawn
from agents_tray.presentation.texts import Texts, state_texts
from agents_tray.protocol.models import FolderAnswers, FolderReview, FolderState, LaunchRequest, Machine
from agents_tray.protocol.rpc import BackendError
from agents_tray.ui.folders.review_view import REVIEW_WINDOW_SIZE, FolderReviewView
from agents_tray.ui.machines.add_machine_view import WINDOW_SIZE, AddMachineView
from agents_tray.ui.machines.clean_view import CLEAN_WINDOW_SIZE, CleanView
from agents_tray.ui.panel_window import PanelWindow
from agents_tray.ui.settings.controls import Binder

if TYPE_CHECKING:
    from agents_tray.ui.controller import TrayController

_log = logging.getLogger(__name__)

FALLBACK_RESCAN_DELAYS = (1, 3)
"""Seconds after a server connected when the card scans again, for a backend that does not raise `state.changed` when
a server's scan answer brings news (see _fallback_rescans)."""


class MachinesLink:
    def __init__(self, controller: TrayController) -> None:
        self._controller = controller
        self.machines: tuple[Machine, ...] = ()
        self._connected: frozenset[str] = frozenset()
        self.add_window: PanelWindow | None = None
        self._add_model: AddMachineViewModel | None = None
        self._clean_window: PanelWindow | None = None
        self._review_window: PanelWindow | None = None

    @property
    def add_window_active(self) -> bool:
        """The Add machine window is the active one: its key file picker belongs to it."""
        return self.add_window is not None and self.add_window.is_active()

    def start(self) -> None:
        """Hooks the machines' notifications and windows; called once the card's view model exists."""
        controller = self._controller
        backend, actions, model = controller.backend, controller.actions, controller.model
        if backend is None or actions is None or model is None:
            return
        backend.machines_changed.connect(lambda change: self._show(change.machines))
        backend.machines_progress.connect(actions.report_progress)
        backend.reconnected.connect(self.reload)
        actions.open_add_machine_window = self.open_add_machine
        actions.open_clean_window = self.open_clean
        actions.review_folder = self.review_folder
        actions.name_of_machine = self._name_of
        actions.launch_waiting.connect(self._launch_waiting)
        model.folder_requested.connect(self._show_folder)
        model.machine_requested.connect(lambda machine_id: self._show_page(SettingsPageId.MACHINES, machine_id))
        self.reload()

    def reload(self) -> None:
        spawn(self._load(), _log, "machines: list")

    def retext(self) -> None:
        """A language change renames the open machine windows' contents."""
        texts = self._texts()
        if texts is None:
            return
        if self._add_model is not None:
            self._add_model.show_texts(texts)
        if self.add_window is not None:
            self.add_window.rename(texts.add_machine_title)

    async def _load(self) -> None:
        backend = self._controller.backend
        if backend is None:
            return
        try:
            machines = await backend.machines.list()
        except BackendError as error:
            _log.error("machines: the list could not be read: %s", error.message)
            return
        self._show(machines)

    def _show(self, machines: Sequence[Machine]) -> None:
        controller = self._controller
        self.machines = tuple(machines)
        if controller.model is not None:
            controller.model.machines = self.machines
        settings = controller.panels.settings_model
        if settings is not None:
            settings.show_machines(self.machines)
        if controller.backend is not None and controller.model is not None and controller.last is not None:
            controller.model.apply(controller.last, controller.backend.state)
        # A server just connected: a scan now starts the backend's read of it (the answer brings the server's agents
        # and subscriptions with `state.changed`, on which the card scans again), not the timer's next one.
        connected = frozenset(m.id for m in self.machines if m.connection is not None and m.connection.is_connected)
        if connected - self._connected:
            controller.refresh_now()
            self._fallback_rescans()
        self._connected = connected

    def _fallback_rescans(self) -> None:
        """FALLBACK for a backend that does not raise `state.changed` when a server's scan answer brings news (the
        first answer on a link, other agents or a plan): two more scans fetch what the first one only started. Delete
        this function, its call and FALLBACK_RESCAN_DELAYS once the backend raises it."""
        for delay in FALLBACK_RESCAN_DELAYS:
            GLib.timeout_add_seconds(delay, self._rescan_once)

    def _rescan_once(self) -> bool:
        self._controller.refresh_now()
        return GLib.SOURCE_REMOVE

    def _texts(self) -> Texts | None:
        backend = self._controller.backend
        return state_texts(backend.state) if backend is not None else None

    def _name_of(self, machine_id: str | None) -> str:
        return next((machine.name for machine in self.machines if machine.id == machine_id), machine_id or "")

    def _launch_waiting(self, waiting: tuple[str, LaunchRequest]) -> None:
        model = self._controller.model
        if model is not None:
            model.launch_waiting(*waiting)

    def _show_page(self, page: SettingsPageId, machine_id: str | None) -> None:
        self._controller.panels.show_settings_page(page, machine_id)

    def _show_folder(self, folder: FolderState) -> None:
        panels = self._controller.panels
        panels.show_settings()
        if panels.settings_model is not None:
            panels.settings_model.show_folder(folder.machine_id, folder.local_folder)

    # The windows.

    def _panel(self, name: str, title: str, size: tuple[int, int], content: Gtk.Widget) -> PanelWindow:
        controller = self._controller
        window = PanelWindow(controller.application, title, name, size, content)
        window.present()
        return window

    def open_add_machine(self) -> None:
        if self.add_window is not None:
            self.add_window.present()
            return
        actions, texts = self._controller.actions, self._texts()
        if actions is None or texts is None:
            return
        model = AddMachineViewModel(actions, texts, self._controller.installed_agents())
        binder = Binder()
        view = AddMachineView(self._controller.theme, model, binder)
        window = self._panel("add-machine", texts.add_machine_title, WINDOW_SIZE, view)

        def added(machine: Machine) -> None:
            # The settings show the new server; the window the person set it up in stays in front with its result.
            self._show_page(SettingsPageId.MACHINES, machine.id)
            window.present()

        def dismissed() -> None:
            if not model.run.is_running:
                window.close()

        def closed(_window: Adw.Window) -> bool:
            model.closed()
            view.release()
            binder.release()
            self.add_window = None
            self._add_model = None
            return False

        model.close_requested.connect(window.close)
        model.machine_added.connect(added)
        window.dismissed.connect(dismissed)
        window.connect("close-request", closed)
        self.add_window = window
        self._add_model = model
        view.focus_first()

    def open_clean(self, machine: Machine) -> None:
        if self._clean_window is not None:
            self._clean_window.close()
        actions, texts = self._controller.actions, self._texts()
        if actions is None or texts is None:
            return
        model = CleanMachineViewModel(actions, texts, machine.name, machine.id, None)
        binder = Binder()
        holder: list[PanelWindow] = []
        view = CleanView(self._controller.theme, model, binder, lambda: holder[0].close() if holder else None)
        window = self._panel(
            "clean-machine", texts.format_with(texts.clean_title, machine.name), CLEAN_WINDOW_SIZE, view
        )
        holder.append(window)

        def dismissed() -> None:
            if not model.run.is_running:
                window.close()

        def closed(_window: Adw.Window) -> bool:
            model.detach()
            view.release()
            binder.release()
            if self._clean_window is window:
                self._clean_window = None
            return False

        window.dismissed.connect(dismissed)
        window.connect("close-request", closed)
        self._clean_window = window

    async def review_folder(self, review: FolderReview, for_launch: bool) -> FolderAnswers | None:
        """A folder's review in its window: the answers, or None when it was cancelled or closed."""
        if self._review_window is not None:
            self._review_window.close()
        texts = self._texts()
        if texts is None:
            return None
        model = FolderReviewViewModel(review, self._name_of(review.machine_id), for_launch, texts)
        binder = Binder()
        view = FolderReviewView(model, binder)
        window = self._panel("folder-review", model.title, REVIEW_WINDOW_SIZE, view)
        answer: asyncio.Future[FolderAnswers | None] = asyncio.get_running_loop().create_future()

        def confirmed(answers: FolderAnswers) -> None:
            if not answer.done():
                answer.set_result(answers)
            window.close()

        def closed(_window: Adw.Window) -> bool:
            if not answer.done():
                answer.set_result(None)
            binder.release()
            if self._review_window is window:
                self._review_window = None
            return False

        model.confirmed.connect(confirmed)
        model.cancelled.connect(window.close)
        window.dismissed.connect(window.close)
        window.connect("close-request", closed)
        self._review_window = window
        view.focus_first()
        return await answer
