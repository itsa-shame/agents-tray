"""Settings › Agents › MCP server: the tokens (SettingsViewModel.Mcp.cs, TokenSheetViewModel.cs)."""

from __future__ import annotations

import dataclasses

from agents_toolkit.domain import agent_tokens
from agents_toolkit.presentation.settings import tokens_page
from agents_toolkit.presentation.settings.sheets.token_sheet import TokenSheet
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import AgentSessions, AgentToken, Language
from presentation.settings.settings_fakes import (
    CODEX,
    MAIN,
    WORK,
    FakeSettingsActions,
    open_settings,
    run,
    settle,
    show,
)

T = texts_for(Language.EN)
TILES = (MAIN, WORK, CODEX, dataclasses.replace(MAIN, machine_id="build"))
WORK_TOKEN = AgentToken(
    id="t1", name="Work", allowed=AgentSessions(open=True, headless=True, send=True), subscriptions=("main", "codex")
)
REVIEW = AgentToken(id="t2", name="Review", allowed=AgentSessions(open=True), subscriptions=())
TOKENS = (WORK_TOKEN, REVIEW)


def _sheet(token: AgentToken, kept: list[AgentToken]) -> TokenSheet:
    return TokenSheet(T, token, TOKENS, tokens_page.local(TILES), kept.append)


def test_a_row_says_what_the_token_allows_and_who_has_it() -> None:
    rows = tokens_page.rows(TOKENS, "t2", TILES, T)

    assert [row.name for row in rows] == ["Work", "Review"]
    assert [row.rights for row in rows] == ["open and send; run without a terminal", "open"]
    assert [row.subscriptions for row in rows] == [
        f"{tokens_page.name_of(MAIN)}, {tokens_page.name_of(CODEX)}",
        "none",
    ]
    assert [row.is_selected for row in rows] == [False, True]


def test_a_token_takes_its_subscriptions_from_the_others() -> None:
    tokens = agent_tokens.with_token(TOKENS, dataclasses.replace(REVIEW, subscriptions=("codex",)))

    assert [token.subscriptions for token in tokens] == [("main",), ("codex",)]
    assert not agent_tokens.equals(TOKENS, (WORK_TOKEN, dataclasses.replace(REVIEW, skill=True)))


def test_sending_goes_with_opening() -> None:
    sheet = _sheet(WORK_TOKEN, [])

    sheet.toggle_open()
    assert not sheet.allowed.send
    sheet.toggle_send()
    assert not sheet.allowed.send
    sheet.toggle_open()
    sheet.toggle_send()
    assert sheet.allowed.send


def test_the_sheet_drafts_the_token_and_cancel_drafts_nothing() -> None:
    kept: list[AgentToken] = []
    sheet = _sheet(REVIEW, kept)
    assert sheet.primary_text == T.config_done
    assert [row.id for row in sheet.subscription_rows] == [MAIN.id, WORK.id, CODEX.id]
    assert [row.note for row in sheet.subscription_rows] == ['now has the token "Work"', "", 'now has the token "Work"']

    sheet.name = " Second opinion "
    sheet.toggle_headless()
    assert not sheet.skill
    sheet.toggle_skill()
    sheet.toggle_subscription("main")
    assert sheet.subscription_rows[0].is_checked
    sheet.primary()

    assert kept == [
        AgentToken(
            id="t2",
            name="Second opinion",
            allowed=AgentSessions(open=True, headless=True),
            subscriptions=("main",),
            skill=True,
        )
    ]
    cancelled: list[AgentToken] = []
    _sheet(REVIEW, cancelled).close()
    assert cancelled == []


def test_a_token_needs_a_name_of_its_own_and_something_to_allow() -> None:
    sheet = _sheet(REVIEW, [])

    sheet.name = "work"
    assert (sheet.problem, sheet.can_primary) == (T.token_name_taken, False)
    sheet.name = "  "
    assert (sheet.problem, sheet.can_primary) == ("", False)
    sheet.name = "Review"
    sheet.toggle_open()
    assert (sheet.problem, sheet.can_primary) == (T.token_nothing_allowed, False)


def test_a_new_token_is_drafted_and_can_be_copied_once_it_is_saved() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions())
        show(opened, tiles=(MAIN, WORK, CODEX))
        view_model = opened.view_model
        assert view_model.has_no_tokens and not view_model.can_edit_token

        view_model.add_token()
        sheet = view_model.sheet
        assert isinstance(sheet, TokenSheet) and sheet.name == "Token 1"
        sheet.toggle_subscription("main")
        sheet.primary()

        assert [row.name for row in view_model.token_rows] == ["Token 1"]
        assert view_model.can_edit_token and not view_model.can_copy_token
        view_model.copy_token()
        await settle()
        assert opened.actions.named("copy_token") == []

        view_model.ok()
        saved = opened.actions.applied[-1].agent_tokens
        assert saved is not None and saved[0].subscriptions == ("main",) and saved[0].skill

    run(scenario)
