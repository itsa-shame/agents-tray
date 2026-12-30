"""The browsers on this computer (the Windows client's Common/Shell/AgentActions.Browsers.cs;
docs/chrome-profiles/PLAN.md): listed for the subscriptions page, a profile opened or made, the Add subscription
window's choice saved.

The C# partial class is a base class here: BrowserActions derives from MasterActions, AgentActions from it.
"""

from __future__ import annotations

import logging

from agents_toolkit.domain import browsers
from agents_toolkit.domain.text import equals_ignore_case
from agents_toolkit.presentation.shell.agent_actions_memory import MemoryPageActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.protocol.models import (
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    LaunchOutcomeFailed,
    NewBrowserProfile,
    SettingsDraft,
)
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class BrowserActions(MemoryPageActions):
    async def list_browsers(self) -> BrowserInventory:
        """The browsers installed here and their profiles; none when the backend could not say."""
        try:
            return await self._backend.browsers.list()
        except BackendError:
            _log.exception("browsers: could not list them")
            return browsers.NO_BROWSERS

    def open_browser(self, profile: BrowserProfile) -> None:
        """The browser started on the profile; a failure is told."""
        spawn(self._tell(self._backend.browsers.open(profile), self._texts.action_error), _log, "browsers: open")

    def set_browser_profile(self, agent: AgentKind, name: str, profile: BrowserProfile) -> None:
        """The Add subscription window's last step: the profile of the subscription just added here, found by its name
        (names are unique per agent), saved with the rest of the profiles."""
        account_id = self.local_account_id(agent, name)
        if account_id is None:
            _log.warning("browsers: the new %s subscription is not listed yet", agent.value)
            return
        chosen = browsers.with_profile(self._state.config.browsers, account_id, profile)
        self._change(lambda: self._backend.settings.apply(SettingsDraft(browsers=chosen)))

    def local_account_id(self, agent: AgentKind, name: str) -> str | None:
        """This computer's subscription of the agent by its name (names are unique per agent)."""
        return next(
            (
                account.id
                for account in reversed(self._state.accounts.accounts)
                if account.is_local and account.agent == agent and equals_ignore_case(account.name, name)
            ),
            None,
        )

    async def create_browser_profile(
        self, browser: BrowserKind, agent: AgentKind, account_id: str
    ) -> BrowserProfile | None:
        """A new profile for the subscription (the browser started on it); a failure is told and gives None."""
        try:
            created = await self._backend.browsers.create(browser, agent, account_id)
        except BackendError as error:
            _log.exception("browsers: could not make a profile")
            created = NewBrowserProfile(outcome=LaunchOutcomeFailed(error=error.message))
        if created.profile is None:
            await self._tell_outcome(created.outcome, self._texts.action_error)
        return created.profile
