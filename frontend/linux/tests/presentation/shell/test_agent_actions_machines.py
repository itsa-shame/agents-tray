"""The actions with a server's subscriptions in the published state (protocol 4; Common/Shell/AgentActions.cs as the
WinUI client sends them): every call names the subscription's machine, nothing of a server's starts here."""

from __future__ import annotations

import asyncio
import dataclasses

from agents_tray.domain import accounts
from agents_tray.protocol import api
from agents_tray.protocol.models import Account, AccountsState, AgentKind
from presentation.shell.fakes import NOW, make_accounts, make_shell, recent_row, settle

SERVER = "build-server"
SERVER_MAIN = Account(id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE,
                      machine_id=SERVER)  # fmt: skip


def with_server(default_key: str = accounts.MAIN_ID) -> AccountsState:
    state = make_accounts()
    return dataclasses.replace(state, accounts=(*state.accounts, SERVER_MAIN), default_account_id=default_key)


def test_new_agent_on_a_server_default_names_the_server_and_starts_nothing_here() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=with_server("build-server/main"))
        shell.actions.new_agent_with(None, AgentKind.CLAUDE)
        await settle()

        (request,) = shell.backend.launched()
        assert request.machine_id == SERVER
        assert request.account_id == accounts.MAIN_ID

    asyncio.run(scenario())


def test_a_claude_session_resumes_on_the_default_only_on_the_default_s_machine() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=with_server("build-server/main"))
        local = recent_row(AgentKind.CLAUDE, None)
        shell.actions.resume(local)
        shell.actions.resume(dataclasses.replace(local, machine_id=SERVER))
        await settle()

        here, there = shell.backend.launched()
        assert (here.machine_id, here.account_id) == (None, accounts.MAIN_ID)
        assert (there.machine_id, there.account_id) == (SERVER, accounts.MAIN_ID)

    asyncio.run(scenario())


def test_a_server_tile_s_configuration_and_launch_method_name_its_machine() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=with_server())
        shell.actions.set_subscription_config(AgentKind.CLAUDE, accounts.MAIN_ID, "plan", SERVER)
        shell.actions.set_subscription_launch(AgentKind.CLAUDE, accounts.MAIN_ID, "kitty", SERVER)
        shell.actions.set_subscription_launch(AgentKind.CLAUDE, accounts.MAIN_ID, "foot")
        await settle()

        assert shell.backend.params_of(api.SETTINGS_SET_SUBSCRIPTION_CONFIG) == [
            {"machineId": SERVER, "agent": "claude", "accountId": "main", "choice": "plan"}
        ]
        assert shell.backend.params_of(api.SETTINGS_SET_SUBSCRIPTION_LAUNCH) == [
            {"machineId": SERVER, "agent": "claude", "accountId": "main", "appId": "kitty"},
            {"agent": "claude", "accountId": "main", "appId": "foot"},
        ]

    asyncio.run(scenario())
