"""The subscriptions page's browser profile (UI/Components/Settings/ViewModels/SettingsViewModel.Browsers.cs;
docs/chrome-profiles/PLAN.md): under the table, for the selected subscription of this computer, the Chrome or Edge
profile the tray opens for it (drafted like the rest of the page), Open browser and New profile. Claude in Chrome
connects to the session of the account the extension is signed in to, so a Claude subscription with a profile starts
with the browser tools on; for Codex and Antigravity the profile is only opened. The browsers are read when the page
opens and after a new profile."""

from __future__ import annotations

import logging

from agents_toolkit.domain import browsers
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings import browser_profile_page as profile_page
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import BrowserInventory, BrowserProfile, SubscriptionBrowser

_log = logging.getLogger(__name__)


class BrowsersPart(SettingsBase):
    _browser_options: tuple[SelectOption[str], ...]
    _browsers: BrowserInventory
    _browsers_read: bool
    _creating_browser_profile: bool
    _loading_browsers: bool

    def _init_browsers(self) -> None:
        self._browser_options = ()
        self._browsers = browsers.NO_BROWSERS
        self._browsers_read = False
        self._creating_browser_profile = False
        self._loading_browsers = False

    @property
    def show_browser(self) -> bool:
        """A subscription of this computer is selected: a browser runs where the user sits."""
        tile = self._selected_tile
        return tile is not None and tile.machine_id is None

    @property
    def browser_options(self) -> tuple[SelectOption[str], ...]:
        """None, then each installed browser's profiles (Claude's rows mark where the extension is)."""
        return self._browser_options

    @property
    def selected_browser_option(self) -> str:
        profile = self._browser_profile_of(self._selected_tile)
        return profile_page.key_of(profile) if profile is not None else profile_page.NONE

    @property
    def browser_help(self) -> str:
        """What the profile does for the selected subscription's agent."""
        tile = self._selected_tile
        return profile_page.help_for(tile.agent if tile is not None else None, self._t)

    @property
    def has_no_browsers(self) -> bool:
        """Neither Chrome nor Edge was found (once they were read)."""
        return self.show_browser and self._browsers_read and not self._browsers.browsers

    @property
    def can_open_browser(self) -> bool:
        return self._browser_profile_of(self._selected_tile) is not None

    @property
    def can_create_browser_profile(self) -> bool:
        return self.show_browser and len(self._browsers.browsers) > 0 and not self._creating_browser_profile

    @property
    def _shown_browsers(self) -> tuple[SubscriptionBrowser, ...]:
        """The profiles the page shows: the drafted ones, else the saved ones."""
        if self._draft.browsers is not None:
            return self._draft.browsers
        return self._config.browsers if self._config is not None else browsers.NONE

    def choose_browser_profile(self, key: str | None) -> None:
        """The select: the option's value (`browser/folder`, "" for none) is drafted for the selected subscription."""
        tile = self._selected_tile
        if tile is None or tile.machine_id is not None:
            return
        self._draft_browser_profile(tile, profile_page.profile_of(key))

    def open_browser(self) -> None:
        profile = self._browser_profile_of(self._selected_tile)
        if profile is not None:
            self._actions.open_browser(profile)

    def new_browser_profile(self) -> None:
        """A new profile in the browser of the chosen one (else the first found), drafted for the subscription."""
        start(self._new_browser_profile_async(), _log, "making a browser profile")

    async def _new_browser_profile_async(self) -> None:
        tile = self._selected_tile
        if tile is None or tile.machine_id is not None:
            return
        browser = profile_page.browser_for_new(self._browsers, self._browser_profile_of(tile))
        if browser is None:
            return
        self._creating_browser_profile = True
        self._raise_browser()
        try:
            profile = await self._actions.create_browser_profile(browser, tile.agent, tile.id)
            if profile is not None:
                self._draft_browser_profile(tile, profile)
                self._refresh_browsers()
        finally:
            self._creating_browser_profile = False
            self._raise_browser()

    def _draft_browser_profile(self, tile: AccountRow, profile: BrowserProfile | None) -> None:
        chosen = browsers.with_profile(self._shown_browsers, tile.key, profile)
        self._change(self._with_draft(browsers=chosen))

    def _browser_profile_of(self, tile: AccountRow | None) -> BrowserProfile | None:
        if tile is None or tile.machine_id is not None:
            return None
        return browsers.profile_for(self._shown_browsers, tile.key)

    def _refresh_browsers(self) -> None:
        if not self._loading_browsers:
            start(self._load_browsers_async(), _log, "reading the browsers")

    async def _load_browsers_async(self) -> None:
        self._loading_browsers = True
        try:
            self._browsers = await self._actions.list_browsers()
        finally:
            self._loading_browsers = False
            self._browsers_read = True
            self._update_browser()

    def _forget_browsers(self) -> None:
        """The settings closed: the browsers are read again at the next opening."""
        self._browsers_read = False

    def _update_browser(self) -> None:
        if not self._browsers_read and self.show_browser:
            self._refresh_browsers()
        tile = self._selected_tile
        self._set(
            "browser_options",
            profile_page.options(
                self._browsers, self._browser_profile_of(tile), tile.agent if tile is not None else None, self._t
            ),
        )
        self._raise_browser()

    def _raise_browser(self) -> None:
        self.changed(
            "show_browser",
            "selected_browser_option",
            "browser_help",
            "has_no_browsers",
            "can_open_browser",
            "can_create_browser_profile",
        )
