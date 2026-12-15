"""What the Add subscription window asks of the shell (the Windows client's
Components/Subscriptions/ViewModels/IAddSubscriptionActions.cs), each call on the machine chosen (None: this computer).
AgentActions has every one of them already (the settings' and the card's calls)."""

from __future__ import annotations

from collections.abc import Sequence
from typing import Protocol

from agents_tray.protocol.models import AgentKind, InstallMethod, SeedItem, SwitchPlan


class AddSubscriptionActions(Protocol):
    async def add_account(self, machine_id: str | None, name: str, token: str) -> str | None:
        """A Claude subscription from a setup token; the error text, or None when it was added."""
        ...

    def open_setup_token(self, machine_id: str | None) -> None:
        """A terminal running `claude setup-token` there (a server's through ssh)."""
        ...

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
        self, machine_id: str | None, agent: AgentKind, name: str, items: Sequence[SeedItem]
    ) -> str | None:
        """A subscription with a folder of its own, then its sign-in; the error text, or None."""
        ...

    def master_name(self, machine_id: str | None, agent: AgentKind) -> str:
        """The agent's master there, as the form's copy line names it; "" when none is listed."""
        ...

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]: ...

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan: ...

    def install_agent(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> None:
        """A terminal installing the agent there with the method."""
        ...
