"""What the card's view model and the tray controller call on the settings' view model.

C#'s CardViewModel made its SettingsViewModel itself; here the controller makes it and hands it over, so the card and
the settings are ported apart. presentation.settings.view_model.SettingsViewModel satisfies this protocol.
"""

from __future__ import annotations

from collections.abc import Mapping, Sequence
from datetime import datetime
from typing import Protocol

from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.protocol.models import (
    AccountsState,
    AppConfig,
    BackendInfo,
    FolderState,
    HotkeyAction,
    Machine,
    ServerSettings,
    SessionsSnapshot,
)


class PublishedState(Protocol):
    """The backend's state as the settings read it (protocol.backend.BackendState)."""

    @property
    def config(self) -> AppConfig: ...

    @property
    def accounts(self) -> AccountsState: ...

    @property
    def servers(self) -> tuple[ServerSettings, ...]: ...

    @property
    def info(self) -> BackendInfo: ...


class CardSettings(Protocol):
    def set_known_folders(self, folders: Sequence[str]) -> None:
        """The folders the history and the card know, offered by the history folders page."""
        ...

    def set_launch_folders(self, recent: Sequence[str], uses: Mapping[str, datetime]) -> None:
        """The recent folders "New agent in" offers and when an agent last started in each on this computer, by
        folder key (Settings › Launch › Folders)."""
        ...

    def apply(self, state: PublishedState, tiles: Sequence[AccountRow], scan: SessionsSnapshot) -> None:
        """The saved settings and every subscription of every machine as the card shows them (hidden tiles too: this
        computer's, then each server's; each page takes the ones it lists); `scan`: the card's last scan, the agents
        installed and signed in on each machine."""
        ...

    def show_machines(self, machines: Sequence[Machine]) -> None:
        """The machines as machines.list / machines.changed gave them, this computer first (Settings › Machines, the
        machine selects)."""
        ...

    def show_folders(self, folders: Sequence[FolderState]) -> None:
        """The folder mappings as folders.list / folders.changed gave them (Settings › Machines' folders)."""
        ...

    def show_folder(self, machine_id: str, local_folder: str) -> None:
        """Settings › Machines on one of a server's folders (a session row's Resolve)."""
        ...

    def closed(self) -> None:
        """The settings were closed: drafts and forms are dropped."""
        ...

    def show_page(self, page: SettingsPageId, machine_id: str | None = None) -> None:
        """The settings on `page`; with a machine, the Subscriptions or Installations page shows it, the Machines page
        selects it."""
        ...

    def cancel_editing(self) -> bool:
        """Esc: closes an open form or editor; False when none was open."""
        ...

    def set_taken(self, taken: Sequence[HotkeyAction]) -> None:
        """The shortcuts another app holds."""
        ...
