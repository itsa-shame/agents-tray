"""The panels that replace the card's content: the session search and the settings where they open inside the card
(UI/Components/Card/ViewModels/CardViewModel.cs, the panels' part). Adding a subscription opens a window of its own
(the Add subscription window)."""

from __future__ import annotations

from agents_toolkit.presentation.card.view_model_state import CardState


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
    def show_main(self) -> bool:
        return not self.show_search_panel and not self.show_settings_panel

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

    def _set_searching(self, value: bool) -> None:
        if self._set("searching", value):
            self.changed("show_main", "show_search_panel")
            self.searching_changed.emit()

    def _set_settings_open(self, value: bool) -> None:
        if self._set("settings_open", value):
            self.changed("show_main", "show_settings_panel")
            self.settings_open_changed.emit()
