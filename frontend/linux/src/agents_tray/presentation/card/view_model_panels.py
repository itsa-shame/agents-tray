"""The panels that replace the card's content: the add-subscription form, the session search and the settings where
they open inside the card (UI/Components/Card/ViewModels/CardViewModel.cs, the panels' part)."""

from __future__ import annotations

import asyncio
import logging
from typing import Any

from agents_tray.presentation.card.view_model_state import CardState
from agents_tray.presentation.tasks import spawn

_log = logging.getLogger(__name__)


class PanelsMixin(CardState):
    @property
    def searching(self) -> bool:
        """The session search is open: in its own window, or in place of the card's content (search_in_card)."""
        return self._searching

    @property
    def show_search_panel(self) -> bool:
        return self._searching and self._search_in_card

    @property
    def settings_open(self) -> bool:
        """The settings are open: in their own window, or in place of the card's content (settings_in_card)."""
        return self._settings_open

    @property
    def show_settings_panel(self) -> bool:
        return self._settings_open and self._settings_in_card

    @property
    def adding(self) -> bool:
        """The add-subscription panel replaces the card's content while it is open."""
        return self._adding

    @property
    def show_main(self) -> bool:
        return not self._adding and not self.show_search_panel and not self.show_settings_panel

    @property
    def account_name(self) -> str:
        return self._account_name

    @account_name.setter
    def account_name(self, value: str) -> None:
        self._set("account_name", value)

    @property
    def account_token(self) -> str:
        """The token being typed; cleared whenever the panel closes or the subscription was added."""
        return self._account_token

    @account_token.setter
    def account_token(self, value: str) -> None:
        self._set("account_token", value)

    @property
    def add_error(self) -> str | None:
        return self._add_error

    @property
    def has_add_error(self) -> bool:
        return self._add_error is not None

    @property
    def busy(self) -> bool:
        """The subscription is being added: the add button is disabled (C#: ConfirmAddCommand's CanExecute)."""
        return self._busy

    def open_search(self) -> None:
        """ "History": opens the search afresh, or, while it is already open (in its window, with the card opened
        again), only brings it forward with the query and the tab kept (search_shown_again): starting it over left it
        saying "Reading sessions…" behind other windows, since nothing read them again."""
        if self._searching:
            self.search_shown_again.emit()
            return
        self._search.begin(self._t)
        self._set_searching(True)

    def close_search(self) -> None:
        self._set_searching(False)

    def open_settings(self) -> None:
        """Opens the settings (the tray menu's "Settings…", the gear)."""
        self._set_settings_open(True)

    def close_settings(self) -> None:
        if self._settings_open:
            self._set_settings_open(False)
            self._settings.closed()

    def request_settings(self) -> None:
        """The gear at the bottom of the card (settings_requested)."""
        self.settings_requested.emit()

    def request_installations(self) -> None:
        """The button of a card without agents (installations_requested)."""
        self.installations_requested.emit()

    def start_add(self) -> None:
        self._set_adding(True)

    def cancel_add(self) -> None:
        self.close_add()

    def close_add(self) -> None:
        self._set("account_token", "")
        self._set("account_name", "")
        self._set_add_error(None)
        self._set_adding(False)

    def get_token(self) -> None:
        """Opens a terminal running `claude setup-token`."""
        self._actions.open_setup_token(None)

    def confirm_add(self) -> asyncio.Task[Any] | None:
        """The add button: adds the Claude subscription; None (nothing started) while one is being added."""
        if self._busy:
            return None
        self._set("busy", True)
        return spawn(self._add_account(), _log, "adding a subscription")

    async def _add_account(self) -> None:
        try:
            self._set_add_error(await self._actions.add_account(None, self._account_name, self._account_token))
            if self._add_error is None:
                self.close_add()
        finally:
            self._set("account_token", "" if self._add_error is None else self._account_token)
            self._set("busy", False)

    def _set_searching(self, value: bool) -> None:
        if self._set("searching", value):
            self.changed("show_main", "show_search_panel")
            self.searching_changed.emit()

    def _set_settings_open(self, value: bool) -> None:
        if self._set("settings_open", value):
            self.changed("show_main", "show_settings_panel")
            self.settings_open_changed.emit()

    def _set_adding(self, value: bool) -> None:
        if self._set("adding", value):
            self.changed("show_main")
            self.adding_changed.emit()

    def _set_add_error(self, value: str | None) -> None:
        if self._set("add_error", value):
            self.changed("has_add_error")
