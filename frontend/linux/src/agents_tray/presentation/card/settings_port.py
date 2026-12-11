"""What the card's view model and the tray controller call on the settings' view model.

C#'s CardViewModel made its SettingsViewModel itself; here the controller makes it and hands it over, so the card and
the settings are ported apart. presentation.settings.view_model.SettingsViewModel satisfies this protocol.
"""

from __future__ import annotations

from collections.abc import Sequence
from typing import Protocol

from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.protocol.models import AccountsState, AgentKind, AppConfig, BackendInfo, HotkeyAction, ServerSettings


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

    def apply(
        self,
        state: PublishedState,
        tiles: Sequence[AccountRow],
        installed: Sequence[AgentKind],
        signed_in: Sequence[AgentKind],
    ) -> None:
        """The saved settings, the subscriptions as the card shows them and what is installed and signed in."""
        ...

    def closed(self) -> None:
        """The settings were closed: drafts and forms are dropped."""
        ...

    def show_page(self, page: SettingsPageId) -> None: ...

    def begin_add_folder(self, agent: AgentKind) -> None:
        """Opens the form for a Codex or Antigravity subscription in a folder of its own."""
        ...

    def cancel_editing(self) -> bool:
        """Esc: closes an open form or editor; False when none was open."""
        ...

    def set_taken(self, taken: Sequence[HotkeyAction]) -> None:
        """The shortcuts another app holds."""
        ...
