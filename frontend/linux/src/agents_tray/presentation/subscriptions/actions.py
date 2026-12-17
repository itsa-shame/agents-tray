"""What the Add subscription window asks of the shell (the Windows client's
Components/Subscriptions/ViewModels/IAddSubscriptionActions.cs), each call on the machine chosen (None: this computer).
AgentActions has every one of them already (the settings' and the card's calls)."""

from __future__ import annotations

from collections.abc import Sequence
from typing import Protocol

from agents_tray.presentation.shell.agent_actions_master import TransferAnswer
from agents_tray.protocol.models import (
    Account,
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    InstallMethod,
    SeedItem,
    SwitchPlan,
    TransferKind,
)


class AddSubscriptionActions(Protocol):
    async def rename_main(self, machine_id: str | None, agent: AgentKind, name: str) -> str | None:
        """The agent's main subscription there under another name in the tray (before its sign-in); the error text,
        or None when it was renamed."""
        ...

    def sign_in(self, machine_id: str | None, agent: AgentKind) -> None:
        """The main Codex or Antigravity subscription's sign-in in a terminal there."""
        ...

    async def seed_choices(self, machine_id: str | None, agent: AgentKind) -> tuple[SeedItem, ...]:
        """What the agent's master there has to copy into a new subscription's folder."""
        ...

    async def add_folder_account(
        self,
        machine_id: str | None,
        agent: AgentKind,
        name: str,
        items: Sequence[SeedItem],
        sources: Sequence[str] = (),
        shared_memory: bool = True,
    ) -> str | None:
        """A subscription with a folder of its own, then its sign-in; the error text, or None."""
        ...

    def master_name(self, machine_id: str | None, agent: AgentKind) -> str:
        """The agent's master there, as the form's copy line names it; "" when none is listed."""
        ...

    def subscriptions_on(self, machine_id: str | None) -> tuple[Account, ...]:
        """The machine's subscriptions: what a new one can take skills, rules and MCP servers from."""
        ...

    async def transfer_preview(
        self,
        machine_id: str | None,
        account_id: str | None,
        agent: AgentKind,
        sources: Sequence[str],
        kinds: Sequence[TransferKind],
    ) -> TransferAnswer:
        """What the sources would copy into a new folder of `agent` there (`account_id` None); nothing is written."""
        ...

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]: ...

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan: ...

    def install_agent(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> None:
        """A terminal installing the agent there with the method."""
        ...

    async def list_browsers(self) -> BrowserInventory:
        """The browsers installed on this computer and their profiles; none when the backend could not say."""
        ...

    async def create_browser_profile(
        self, browser: BrowserKind, agent: AgentKind, account_id: str
    ) -> BrowserProfile | None:
        """A new profile for the subscription (the browser started on it); a failure is told and gives None."""
        ...

    def local_account_id(self, agent: AgentKind, name: str) -> str | None:
        """The id of this computer's subscription `name` of the agent; None while it is not listed."""
        ...

    def set_browser_profile(self, agent: AgentKind, name: str, profile: BrowserProfile) -> None:
        """The profile of the subscription just added on this computer, found by its name, saved."""
        ...
