"""AgentActions over a scripted backend: launches and how their outcomes are told, sessions, subscriptions
(UI/Common/Shell/AgentActions.cs). The MAUI client has no tests of AgentActions; these cover its behaviour."""

from __future__ import annotations

import asyncio
import dataclasses

import pytest

from agents_tray.domain import accounts
from agents_tray.presentation.shell.actions import CardActions, SettingsActions
from agents_tray.presentation.shell.agent_actions import AgentActions
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol import api
from agents_tray.protocol._wire import from_json, obj
from agents_tray.protocol.models import (
    AccountError,
    AccountsChange,
    AgentKind,
    Language,
    LaunchOutcome,
    LaunchOutcomeAgentNotFound,
    LaunchOutcomeClaudeNotFound,
    LaunchOutcomeCliMissing,
    LaunchOutcomeFailed,
    LaunchOutcomeFolderMissing,
    LaunchRequest,
    SeedItem,
    SessionFocusOutcome,
    SessionStop,
    SessionStopOutcomeFailed,
)
from agents_tray.protocol.rpc import BackendErrorCode
from presentation.shell.fakes import (
    CARD,
    HOME,
    TEAM,
    WORK,
    Question,
    make_accounts,
    make_config,
    make_shell,
    raises,
    recent_row,
    returns,
    session_row,
    settle,
    tile,
)

T = texts_for(Language.EN)


def test_agent_actions_satisfy_the_card_and_settings_protocols() -> None:
    shell = make_shell()
    _: CardActions = AgentActions(shell.platform, shell.backend, shell.host, shell.dialogs, lambda: ())
    settings: SettingsActions = shell.actions
    assert isinstance(_, AgentActions)
    assert settings is shell.actions


# Launches


def test_new_agent_on_a_tile_starts_its_agent_on_that_subscription() -> None:
    async def scenario() -> None:
        shell = make_shell(make_config(pinned_folder=HOME + "/pinned"))
        shell.actions.new_agent_on(tile(TEAM.id, AgentKind.CODEX), None)
        shell.actions.new_agent_on(tile(WORK.id), HOME + "/site")
        await settle()

        assert shell.backend.launched() == [
            LaunchRequest(folder=HOME + "/pinned", account_id=TEAM.id, agent=AgentKind.CODEX, sign_in=False),
            LaunchRequest(folder=HOME + "/site", account_id=WORK.id, agent=AgentKind.CLAUDE, sign_in=False),
        ]
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_new_agent_starts_the_default_agent_while_installed_else_the_first_installed_one() -> None:
    async def scenario() -> None:
        state = make_accounts(default_id=WORK.id, codex_default_id=TEAM.id)
        chosen = make_config(default_agent=AgentKind.CODEX, last_folder=HOME + "/last")
        only_claude = make_shell(chosen, state, installed=(AgentKind.CLAUDE,))
        every_agent = make_shell(chosen, state)
        only_claude.actions.new_agent(None)
        every_agent.actions.new_agent(HOME + "/site")
        await settle()

        assert only_claude.backend.launched() == [
            LaunchRequest(folder=HOME + "/last", account_id=WORK.id, agent=AgentKind.CLAUDE, sign_in=False)
        ]
        assert every_agent.backend.launched() == [
            LaunchRequest(folder=HOME + "/site", account_id=TEAM.id, agent=AgentKind.CODEX, sign_in=False)
        ]

    asyncio.run(scenario())


def test_new_agent_with_an_agent_uses_its_default_subscription_and_home_without_a_folder() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=make_accounts(default_id=WORK.id))
        shell.actions.new_agent_with(None, AgentKind.ANTIGRAVITY)
        shell.actions.new_agent_with("", AgentKind.CLAUDE)
        await settle()

        assert shell.backend.launched() == [
            LaunchRequest(
                folder=HOME, account_id=accounts.ANTIGRAVITY_MAIN_ID, agent=AgentKind.ANTIGRAVITY, sign_in=False
            ),
            LaunchRequest(folder="", account_id=WORK.id, agent=AgentKind.CLAUDE, sign_in=False),
        ]

    asyncio.run(scenario())


def test_sign_in_opens_the_main_subscription_of_the_agent_in_the_default_folder() -> None:
    async def scenario() -> None:
        shell = make_shell(make_config(pinned_folder=HOME + "/pinned"))
        shell.actions.sign_in(None, AgentKind.CODEX)
        await settle()

        assert shell.backend.launched() == [
            LaunchRequest(
                folder=HOME + "/pinned", account_id=accounts.CODEX_MAIN_ID, agent=AgentKind.CODEX, sign_in=True
            )
        ]

    asyncio.run(scenario())


def test_resume_runs_claude_on_the_default_subscription_and_others_in_their_subscription_folder() -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=make_accounts(default_id=WORK.id))
        shell.actions.resume(recent_row(AgentKind.CLAUDE, None))
        shell.actions.resume(recent_row(AgentKind.CODEX, TEAM.id))
        shell.actions.resume(recent_row(AgentKind.ANTIGRAVITY, None))
        # A session of a Claude subscription's own folder resumes there.
        shell.actions.resume(recent_row(AgentKind.CLAUDE, "office"))
        await settle()

        assert [(request.account_id, request.agent) for request in shell.backend.launched()] == [
            (WORK.id, AgentKind.CLAUDE),
            (TEAM.id, AgentKind.CODEX),
            (accounts.ANTIGRAVITY_MAIN_ID, AgentKind.ANTIGRAVITY),
            ("office", AgentKind.CLAUDE),
        ]
        first = shell.backend.launched()[0]
        assert first.resume_session_id == "22222222-3333-4444-8555-666666666666"
        assert first.folder == HOME + "/site"
        assert not first.sign_in

    asyncio.run(scenario())


@pytest.mark.parametrize(
    ("outcome", "told"),
    [
        (
            LaunchOutcomeAgentNotFound(agent=AgentKind.CODEX, command="codex"),
            (T.format_with(T.agent_not_found, "Codex"), "codex"),
        ),
        (LaunchOutcomeClaudeNotFound(), (T.claude_not_found, "")),
        (LaunchOutcomeFolderMissing(folder=HOME + "/gone"), (T.launch_error, HOME + "/gone")),
        (LaunchOutcomeCliMissing(path="/opt/agents-tray/cli"), (T.launch_error, "/opt/agents-tray/cli")),
        (LaunchOutcomeFailed(error="no terminal"), (T.launch_error, "no terminal")),
    ],
)
def test_a_launch_that_did_not_start_is_told_to_the_user(outcome: LaunchOutcome, told: tuple[str, str]) -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(outcome)
        shell.actions.new_agent(None)
        await settle()

        assert shell.dialogs.told() == [told]
        assert shell.dialogs.alerts[0].owner == CARD
        assert shell.dialogs.alerts[0].cancel == "OK"
        assert shell.dialogs.alerts[0].held

    asyncio.run(scenario())


def test_a_launch_the_backend_fails_is_told_with_its_message() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.LAUNCH_LAUNCH] = raises("backend gone", BackendErrorCode.UNAVAILABLE)
        shell.actions.new_agent(None)
        await settle()

        assert shell.dialogs.told() == [(T.launch_error, "backend gone")]

    asyncio.run(scenario())


def test_opening_a_folder_tells_its_failure_as_an_action_error() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.LAUNCH_OPEN_FOLDER] = returns(LaunchOutcomeFolderMissing(folder=HOME + "/gone"))
        shell.actions.open_folder(None)
        shell.actions.open_folder("")
        await settle()
        shell.actions.open_folder(HOME + "/gone")
        await settle()

        assert shell.backend.params_of(api.LAUNCH_OPEN_FOLDER) == [{"folder": HOME + "/gone"}]
        assert shell.dialogs.told() == [(T.action_error, ""), (T.action_error, ""), (T.action_error, HOME + "/gone")]

    asyncio.run(scenario())


def test_setup_token_and_data_folder_tell_failures_under_their_titles() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.LAUNCH_SETUP_TOKEN] = returns(LaunchOutcomeFailed(error="no terminal"))
        shell.backend.answers[api.LAUNCH_OPEN_DATA_FOLDER] = returns(LaunchOutcomeFailed(error="no file manager"))
        shell.actions.open_setup_token(None)
        await settle()
        shell.actions.open_data_folder()
        await settle()

        assert shell.dialogs.told() == [(T.launch_error, "no terminal"), (T.action_error, "no file manager")]

    asyncio.run(scenario())


# Sessions


def test_focus_tells_a_window_that_was_not_found_or_could_not_be_reached() -> None:
    async def scenario() -> None:
        shell = make_shell()
        await shell.actions.focus(session_row())
        shell.platform.focus_answer = False
        await shell.actions.focus(session_row("Not there"))
        shell.platform.focus_answer = OSError("no hyprctl")
        await shell.actions.focus(session_row("Broken"))

        assert shell.platform.focused == [4242, 4242, 4242]
        assert shell.dialogs.told() == [(T.window_not_found, "Not there"), (T.window_not_found, "Broken")]

    asyncio.run(scenario())


def test_focus_asks_the_session_s_runner_first_and_searches_only_when_it_did_not() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SESSIONS_FOCUS] = returns(SessionFocusOutcome(handled=True))
        await shell.actions.focus(session_row())
        shell.backend.answers[api.SESSIONS_FOCUS] = raises("gone", BackendErrorCode.UNAVAILABLE)
        await shell.actions.focus(session_row())

        assert shell.backend.params_of(api.SESSIONS_FOCUS) == [{"pid": 4242}, {"pid": 4242}]
        assert shell.platform.focused == [4242]
        assert shell.dialogs.told() == []

    asyncio.run(scenario())


def test_stop_asks_first_and_does_nothing_when_declined() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.dialogs.confirm_answer = False
        await shell.actions.stop(session_row())

        assert shell.dialogs.questions == [
            Question(
                CARD,
                T.stop_title,
                T.format_with(T.stop_text, "Fix the build"),
                T.stop_session,
                T.cancel,
                held=True,
            )
        ]
        assert shell.backend.calls == []

    asyncio.run(scenario())


def test_stop_sends_the_session_and_tells_a_failure() -> None:
    async def scenario() -> None:
        shell = make_shell()
        await shell.actions.stop(session_row())
        shell.backend.answers[api.SESSIONS_STOP] = returns(SessionStopOutcomeFailed(error="access denied"))
        await shell.actions.stop(session_row())
        shell.backend.answers[api.SESSIONS_STOP] = raises("backend gone")
        await shell.actions.stop(session_row())

        row = session_row()
        sent = [from_json(obj(SessionStop), params["stop"]) for params in shell.backend.params_of(api.SESSIONS_STOP)]
        assert (
            sent
            == [
                SessionStop(
                    pid=row.pid, proc_start=row.proc_start, started_at=row.started_at, session_id=row.session_id
                )
            ]
            * 3
        )
        assert shell.dialogs.told() == [(T.action_error, "access denied"), (T.action_error, "backend gone")]

    asyncio.run(scenario())


# Subscriptions


def test_rename_returns_none_the_refusal_text_or_the_failure() -> None:
    async def scenario() -> None:
        shell = make_shell()
        assert await shell.actions.rename_account(None, WORK.id, "Job") is None
        shell.backend.answers[api.SUBSCRIPTIONS_RENAME] = returns(AccountsChange(error=AccountError.NAME_TAKEN))
        assert await shell.actions.rename_account(None, WORK.id, "Main") == T.error_text(AccountError.NAME_TAKEN)
        shell.backend.answers[api.SUBSCRIPTIONS_RENAME] = raises("disk full", BackendErrorCode.STORAGE)
        assert await shell.actions.rename_account(None, WORK.id, "Job") == f"{T.action_error}: disk full"

        assert shell.backend.params_of(api.SUBSCRIPTIONS_RENAME)[0] == {"id": WORK.id, "name": "Job"}
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_removing_a_claude_subscription_asks_and_tells_a_refusal() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.dialogs.confirm_answer = False
        await shell.actions.remove_account(tile(WORK.id))
        assert shell.backend.calls == []

        shell.dialogs.confirm_answer = True
        shell.backend.answers[api.SUBSCRIPTIONS_REMOVE] = returns(AccountsChange(error=AccountError.MAIN_IMMUTABLE))
        await shell.actions.remove_account(tile(WORK.id))

        assert shell.dialogs.questions[0].title == T.remove_title
        assert shell.dialogs.questions[0].message == T.format_with(T.remove_text, "Work")
        assert shell.dialogs.questions[0].accept == T.remove_account
        assert shell.backend.params_of(api.SUBSCRIPTIONS_REMOVE) == [{"id": WORK.id}]
        assert shell.dialogs.told() == [(T.error_text(AccountError.MAIN_IMMUTABLE), "")]

    asyncio.run(scenario())


def _removing(shell_answer: str | None) -> tuple[list[str], list[tuple[str, str]], list[Question]]:
    """Removes Codex's "Team" with the choice answered; the calls made, what was told, the questions asked."""

    async def scenario() -> tuple[list[str], list[tuple[str, str]], list[Question]]:
        shell = make_shell()
        without_team = make_accounts()
        without_team = accounts.remove(without_team, TEAM.id).value or without_team

        def remove(_: object) -> object:
            shell.backend.publish_accounts(without_team)
            return AccountsChange(value=without_team)

        shell.backend.answers[api.SUBSCRIPTIONS_REMOVE] = remove
        shell.dialogs.choose_answer = shell_answer
        await shell.actions.remove_account(tile(TEAM.id, AgentKind.CODEX, "Team", has_folder=True))
        return shell.backend.methods(), shell.dialogs.told(), shell.dialogs.questions

    return asyncio.run(scenario())


def test_removing_a_folder_subscription_offers_keep_delete_or_cancel() -> None:
    keep = T.format_with(T.folder_keep, "Codex")
    _, _, questions = _removing(None)

    assert questions == [
        Question(
            CARD, T.format_with(T.folder_remove_title, "Team"), "", "", T.cancel, T.folder_delete, (keep,), held=True
        )
    ]


@pytest.mark.parametrize(
    ("answer", "calls"),
    [
        (None, []),
        (T.cancel, []),
        (T.format_with(T.folder_keep, "Codex"), [api.SUBSCRIPTIONS_REMOVE]),
        (T.folder_delete, [api.SUBSCRIPTIONS_REMOVE, api.SUBSCRIPTIONS_DELETE_FOLDER]),
    ],
)
def test_the_folder_goes_only_when_delete_was_chosen(answer: str | None, calls: list[str]) -> None:
    methods, told, _ = _removing(answer)

    assert methods == calls
    assert told == []


def test_the_folder_stays_when_the_subscription_was_not_removed() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SUBSCRIPTIONS_REMOVE] = returns(AccountsChange(error=AccountError.NOT_FOUND))
        shell.dialogs.choose_answer = T.folder_delete
        await shell.actions.remove_account(tile(TEAM.id, AgentKind.CODEX, "Team", has_folder=True))

        assert shell.backend.methods() == [api.SUBSCRIPTIONS_REMOVE]
        assert shell.dialogs.told() == [(T.error_text(AccountError.NOT_FOUND), "")]

    asyncio.run(scenario())


def test_a_folder_that_cannot_be_deleted_is_told_after_the_removal() -> None:
    async def scenario() -> None:
        state = make_accounts()
        without_team = accounts.remove(state, TEAM.id).value or state
        shell = make_shell(accounts_state=without_team)
        shell.backend.answers[api.SUBSCRIPTIONS_DELETE_FOLDER] = raises("folder in use")
        shell.dialogs.choose_answer = T.folder_delete
        await shell.actions.remove_account(tile(TEAM.id, AgentKind.CODEX, "Team", has_folder=True))

        assert shell.backend.params_of(api.SUBSCRIPTIONS_DELETE_FOLDER) == [{"agent": "codex", "id": TEAM.id}]
        assert shell.dialogs.told() == [(T.action_error, T.format_with(T.folder_not_deleted, "folder in use"))]

    asyncio.run(scenario())


def test_seed_choices_are_empty_when_the_folder_cannot_be_read() -> None:
    async def scenario() -> None:
        item = SeedItem(key="codex-config", relative_path="config.toml", is_folder=False)
        shell = make_shell()
        shell.backend.answers[api.SUBSCRIPTIONS_SEED_CHOICES] = returns((item,))
        assert await shell.actions.seed_choices(None, AgentKind.CODEX) == (item,)
        shell.backend.answers[api.SUBSCRIPTIONS_SEED_CHOICES] = raises("unreadable")
        assert await shell.actions.seed_choices(None, AgentKind.CODEX) == ()

    asyncio.run(scenario())


def test_adding_a_folder_subscription_opens_its_sign_in_on_the_new_subscription() -> None:
    async def scenario() -> None:
        item = SeedItem(key="codex-config", relative_path="config.toml", is_folder=False)
        shell = make_shell(make_config(last_folder=HOME + "/last"))
        assert await shell.actions.add_folder_account(None, AgentKind.CODEX, "Team", [item]) is None
        await settle()

        sent = shell.backend.params_of(api.SUBSCRIPTIONS_ADD_WITH_FOLDER)[0]
        assert sent["agent"] == "codex"
        assert sent["name"] == "Team"
        assert shell.backend.launched() == [
            LaunchRequest(folder=HOME + "/last", account_id=TEAM.id, agent=AgentKind.CODEX, sign_in=True)
        ]

    asyncio.run(scenario())


def test_a_folder_subscription_that_was_not_added_returns_why_and_opens_nothing() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SUBSCRIPTIONS_ADD_WITH_FOLDER] = returns(
            AccountsChange(error=AccountError.NAME_REQUIRED)
        )
        assert await shell.actions.add_folder_account(None, AgentKind.CODEX, "", []) == T.error_text(
            AccountError.NAME_REQUIRED
        )
        shell.backend.answers[api.SUBSCRIPTIONS_ADD_WITH_FOLDER] = raises("cannot copy")
        assert (
            await shell.actions.add_folder_account(None, AgentKind.CODEX, "Team", [])
            == f"{T.action_error}: cannot copy"
        )
        await settle()

        assert shell.backend.launched() == []

    asyncio.run(scenario())


def test_adding_a_token_subscription_returns_none_the_refusal_or_the_failure() -> None:
    async def scenario() -> None:
        shell = make_shell()
        assert await shell.actions.add_account(None, "Work", "sk-ant-token") is None
        shell.backend.answers[api.SUBSCRIPTIONS_ADD_WITH_TOKEN] = returns(
            AccountsChange(error=AccountError.TOKEN_INVALID)
        )
        assert await shell.actions.add_account(None, "Work", "bad") == T.error_text(AccountError.TOKEN_INVALID)
        shell.backend.answers[api.SUBSCRIPTIONS_ADD_WITH_TOKEN] = raises(
            "no keyring", BackendErrorCode.TOKEN_PROTECTION
        )
        assert await shell.actions.add_account(None, "Work", "sk-ant-token") == f"{T.action_error}: no keyring"

        assert shell.backend.params_of(api.SUBSCRIPTIONS_ADD_WITH_TOKEN)[0] == {"name": "Work", "token": "sk-ant-token"}

    asyncio.run(scenario())


def test_a_server_session_is_stopped_by_its_machine_and_pid() -> None:
    async def scenario() -> None:
        shell = make_shell()
        row = dataclasses.replace(session_row(), machine_id="build-server")
        await shell.actions.stop(row)

        stop = from_json(obj(SessionStop), shell.backend.params_of(api.SESSIONS_STOP)[0]["stop"])
        assert stop.machine_id == "build-server"
        assert stop.pid == 4242

    asyncio.run(scenario())
