"""The actions with a server's subscriptions and sessions (protocol 4; Common/Shell/AgentActions.cs as the WinUI client
sends them): every call names the subscription's machine; a click on a server's session attaches a terminal again or
brings the local runner's forward, never looks for the server's pid here."""

from __future__ import annotations

import asyncio
import dataclasses

from agents_toolkit.domain import accounts
from agents_toolkit.presentation.card.models import SessionRow
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol import api
from agents_toolkit.protocol.models import (
    Account,
    AccountsState,
    AgentKind,
    FolderAnswers,
    FolderReview,
    Language,
    LaunchOutcomeFolderMissing,
    LaunchOutcomeStarted,
    SessionFocusOutcome,
)
from agents_toolkit.protocol.rpc import BackendErrorCode
from presentation.shell.fakes import (
    NOW,
    make_accounts,
    make_shell,
    raises,
    recent_row,
    returns,
    session_row,
    settle,
    tile,
)

T = texts_for(Language.EN)
SERVER = "build-server"
SERVER_MAIN = Account(id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE,
                      machine_id=SERVER)  # fmt: skip
RUNNER_PID = 52010


def with_server(default_key: str = accounts.MAIN_ID) -> AccountsState:
    state = make_accounts()
    return dataclasses.replace(state, accounts=(*state.accounts, SERVER_MAIN), default_account_id=default_key)


def server_row(detached: bool = False) -> SessionRow:
    return dataclasses.replace(session_row(), machine_id=SERVER, detached=detached)


def test_new_agent_on_a_server_tile_names_the_server() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=with_server())
        server_tile = dataclasses.replace(tile(accounts.MAIN_ID, name="Main"), machine_id=SERVER)
        shell.actions.new_agent_on(server_tile, "/home/user/site")
        await settle()

        (request,) = shell.backend.launched()
        assert (request.machine_id, request.account_id, request.folder) == (SERVER, accounts.MAIN_ID, "/home/user/site")
        assert not request.sign_in

    asyncio.run(scenario())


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
        shell.actions.review_folder = no_review
        local = recent_row(AgentKind.CLAUDE, None)
        shell.actions.resume(local)
        copy = "/home/agents-toolkit/projects/site-0a1b2c3d"
        shell.actions.resume(
            dataclasses.replace(local, machine_id=SERVER, cwd=copy, local_folder="/home/user/Projects/site")
        )
        await settle()

        here, there = shell.backend.launched()
        assert (here.machine_id, here.account_id, here.folder) == (None, accounts.MAIN_ID, local.cwd)
        # A server's session resumes through the local folder its copy is of (U20).
        assert (there.machine_id, there.account_id, there.folder) == (
            SERVER,
            accounts.MAIN_ID,
            "/home/user/Projects/site",
        )

    asyncio.run(scenario())


def test_a_server_session_whose_folder_is_no_longer_mapped_says_so_and_launches_nothing() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=with_server())
        copy = "/home/agents-toolkit/projects/site-0a1b2c3d"
        shell.actions.resume(dataclasses.replace(recent_row(AgentKind.CLAUDE, None), machine_id=SERVER, cwd=copy))
        await settle()

        assert shell.backend.launched() == []
        assert shell.dialogs.told() == [(T.launch_error, T.format_with(T.resume_not_mapped, copy))]

    asyncio.run(scenario())


async def no_review(_review: FolderReview, _for_launch: bool) -> FolderAnswers | None:
    return None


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


# A click on a server's session


def test_a_detached_server_session_is_attached_again_as_a_launch() -> None:
    async def scenario() -> None:
        shell = make_shell()
        started: list[str] = []
        shell.actions.launch_started.connect(started.append)
        shell.backend.answers[api.SESSIONS_ATTACH] = returns(LaunchOutcomeStarted(launch_id="attach-1"))
        await shell.actions.focus(server_row(detached=True))

        assert shell.backend.params_of(api.SESSIONS_ATTACH) == [{"machineId": SERVER, "pid": 4242}]
        assert shell.backend.params_of(api.SESSIONS_FOCUS) == []
        assert shell.platform.focused == []
        assert started == ["attach-1"]
        assert shell.dialogs.told() == []

    asyncio.run(scenario())


def test_an_attach_that_did_not_start_is_told_as_a_launch_is() -> None:
    async def scenario() -> None:
        shell = make_shell()
        started: list[str] = []
        shell.actions.launch_started.connect(started.append)
        shell.backend.answers[api.SESSIONS_ATTACH] = raises("not connected", BackendErrorCode.MACHINE_UNAVAILABLE)
        await shell.actions.focus(server_row(detached=True))
        shell.backend.answers[api.SESSIONS_ATTACH] = returns(LaunchOutcomeFolderMissing(folder="/home/user/site"))
        await shell.actions.focus(server_row(detached=True))
        shell.backend.answers[api.SESSIONS_ATTACH] = returns(LaunchOutcomeStarted())
        await shell.actions.focus(server_row(detached=True))

        assert started == []
        assert shell.dialogs.told() == [(T.launch_error, "not connected"), (T.launch_error, "/home/user/site")]
        assert shell.platform.focused == []

    asyncio.run(scenario())


def test_an_attached_server_session_is_brought_forward_by_its_runner_or_through_the_local_runner_s_window() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SESSIONS_FOCUS] = returns(SessionFocusOutcome(handled=True))
        await shell.actions.focus(server_row())
        shell.backend.answers[api.SESSIONS_FOCUS] = returns(SessionFocusOutcome(handled=False, local_pid=RUNNER_PID))
        await shell.actions.focus(server_row())
        shell.platform.focus_answer = False
        await shell.actions.focus(server_row())

        assert shell.backend.params_of(api.SESSIONS_FOCUS) == [{"machineId": SERVER, "pid": 4242}] * 3
        assert shell.backend.params_of(api.SESSIONS_ATTACH) == []
        # Only the local runner's process is looked for here, never the server's pid.
        assert shell.platform.focused == [RUNNER_PID, RUNNER_PID]
        assert shell.dialogs.told() == [(T.window_not_found, "Fix the build")]

    asyncio.run(scenario())


def test_a_server_session_no_terminal_here_shows_is_left_alone() -> None:
    async def scenario() -> None:
        shell = make_shell()
        await shell.actions.focus(server_row())
        shell.backend.answers[api.SESSIONS_FOCUS] = raises("not connected", BackendErrorCode.MACHINE_UNAVAILABLE)
        await shell.actions.focus(server_row())

        assert shell.backend.params_of(api.SESSIONS_FOCUS) == [{"machineId": SERVER, "pid": 4242}] * 2
        assert shell.platform.focused == []
        assert shell.dialogs.told() == []

    asyncio.run(scenario())
