"""After a subscription of this computer is added (the Windows client's AddSubscriptionViewModel.Browser.cs;
docs/chrome-profiles/PLAN.md): its browser profile, chosen among Chrome's and Edge's or made new (Claude's with the
extension's store page). Done saves the choice; closing the window skips it, and Settings › Subscriptions has it
later. A server's subscription closes the window as before."""

from __future__ import annotations

import logging

from agents_toolkit.domain import browsers
from agents_toolkit.presentation.settings import browser_profile_page as profile_page
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.subscriptions.models import SubscriptionForm
from agents_toolkit.presentation.subscriptions.wizard_base import WizardBase
from agents_toolkit.protocol.models import BrowserInventory, BrowserProfile

_log = logging.getLogger(__name__)


class BrowserPart(WizardBase):
    _added_name: str = ""
    _browser_options: tuple[SelectOption[str], ...] = ()
    _browser_profile: BrowserProfile | None = None
    _browsers: BrowserInventory = browsers.NO_BROWSERS
    _browsers_read: bool = False
    _creating_browser_profile: bool = False

    @property
    def show_browser_form(self) -> bool:
        return self._form == SubscriptionForm.BROWSER

    @property
    def browser_intro(self) -> str:
        """ "Choose a browser profile for Work, …\""""
        return self._texts.format_with(self._texts.browser_step_intro, self._added_name)

    @property
    def browser_help(self) -> str:
        return profile_page.help_for(self.agent, self._texts)

    @property
    def browser_options(self) -> tuple[SelectOption[str], ...]:
        return self._browser_options

    @property
    def selected_browser_option(self) -> str:
        profile = self._browser_profile
        return profile_page.key_of(profile) if profile is not None else profile_page.NONE

    @property
    def has_no_browsers(self) -> bool:
        return self._browsers_read and not self._browsers.browsers

    @property
    def can_create_browser_profile(self) -> bool:
        return len(self._browsers.browsers) > 0 and not self._creating_browser_profile

    def choose_browser_profile(self, key: str | None) -> None:
        """The select: the option's value (`browser/folder`, "" for none)."""
        self._browser_profile = profile_page.profile_of(key)
        self._raise_browser_form()

    def new_browser_profile(self) -> None:
        """A new profile in the chosen profile's browser (else the first found), chosen for the subscription."""
        start(self._new_browser_profile_async(), _log, "add subscription: a new browser profile")

    async def _new_browser_profile_async(self) -> None:
        if not self.can_create_browser_profile or not self.show_browser_form:
            return
        browser = profile_page.browser_for_new(self._browsers, self._browser_profile)
        if browser is None:
            return
        self._creating_browser_profile = True
        self._raise_browser_form()
        try:
            # Named after the subscription's id (AgentsToolkit-<id>), as Settings › Subscriptions does.
            account = self._actions.local_account_id(self.agent, self._added_name) or self._added_name
            profile = await self._actions.create_browser_profile(browser, self.agent, account)
            if profile is not None:
                self._browser_profile = profile
                self._browsers = await self._actions.list_browsers()
        finally:
            self._creating_browser_profile = False
            self._raise_browser_form()

    def _start_browser_form(self, name: str) -> None:
        """The subscription `name` was added here: its browser profile next."""
        self._added_name = name
        self._browser_profile = None
        self._set_form(SubscriptionForm.BROWSER)
        start(self._load_browsers(), _log, "add subscription: the browsers")
        self._raise_browser_form()

    async def _load_browsers(self) -> None:
        self._browsers = await self._actions.list_browsers()
        self._browsers_read = True
        self._raise_browser_form()

    def _finish_browser_form(self) -> None:
        """Done: the chosen profile saved for the subscription, then the window closes."""
        if self._browser_profile is not None:
            self._actions.set_browser_profile(self.agent, self._added_name, self._browser_profile)
        self.close()

    def _raise_browser_form(self) -> None:
        self._set(
            "browser_options", profile_page.options(self._browsers, self._browser_profile, self.agent, self._texts)
        )
        self.changed(
            "show_browser_form",
            "browser_intro",
            "browser_help",
            "selected_browser_option",
            "has_no_browsers",
            "can_create_browser_profile",
        )
        self._raise_buttons()
