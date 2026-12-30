"""Session rows' tooltips (UI.Tests/Components/Tips/SessionTooltipTests.cs, with a Linux path)."""

from __future__ import annotations

import dataclasses
from datetime import UTC, datetime, timedelta

from agents_toolkit.domain import accounts
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.presentation.tips import tooltips
from agents_toolkit.presentation.tips.models import TipFact
from agents_toolkit.protocol.models import ActiveSession, AgentKind, Language, RecentSession, SessionStatus

SITE = "/home/user/projects/site"
EN = texts_for(Language.EN)
NOW = datetime(2026, 11, 28, 15, 0, 0, tzinfo=UTC)


def active(percent: int | None, used: int | None = 412_000, window: int | None = 1_000_000) -> ActiveSession:
    return ActiveSession(
        pid=41,
        session_id="11111111-2222-4333-8444-555555555555",
        title="Add dark mode to the settings page",
        status=SessionStatus.BUSY,
        cwd=SITE,
        account_id="main",
        context_percent=percent,
        used_tokens=used,
        window_tokens=window,
        model="claude-opus-5-5",
        started_at=NOW - timedelta(minutes=10),
        proc_start=None,
        agent=AgentKind.CLAUDE,
    )


def recent(**changes: object) -> RecentSession:
    base = RecentSession(
        session_id="abc", title="Title", cwd=SITE, last_activity=NOW, agent=AgentKind.CLAUDE, prompt_text=""
    )
    return dataclasses.replace(base, **changes)


def test_a_running_session_tells_its_title_who_context_model_start_and_folder() -> None:
    tip = tooltips.active(active(85), EN, accounts.initial(NOW), NOW, UTC)

    assert tip.title == "Add dark mode to the settings page"
    assert tip.subtitle == "Claude · Main · working"
    assert tip.has_context
    assert tip.context_percent == 85
    assert tip.context_text == "85% · 412k of 1M"
    assert tip.context_warn
    assert not tip.has_prompts
    assert tip.facts == (TipFact("Model", "claude-opus-5-5"), TipFact("Started", "2026-11-28 14:50 · 10m ago"))
    assert tip.folder == SITE


def test_a_session_without_context_data_says_so() -> None:
    tip = tooltips.active(active(None, None, None), EN, accounts.initial(NOW), NOW, UTC)

    assert not tip.has_context
    assert tip.context_text == "no context data yet"
    assert not tip.context_warn


def test_a_finished_session_tells_its_title_prompts_context_last_activity_and_folder() -> None:
    session = recent(
        title="Release notes",
        last_activity=NOW - timedelta(hours=2),
        agent=AgentKind.CODEX,
        account_id="codex",
        prompt_text="Summarise the merged\n\npull requests\nAdd the date",
        context_percent=23,
        used_tokens=59_000,
        window_tokens=258_400,
        model="gpt-5.5-codex",
    )

    tip = tooltips.recent(session, EN, NOW, accounts.initial(NOW), UTC)

    assert tip.title == "Release notes"
    assert tip.subtitle == "Codex · Main"
    assert tip.prompts == ("Summarise the merged", "pull requests", "Add the date")
    assert tip.context_text == "23% · 59k of 258k"
    assert tip.facts == (TipFact("Model", "gpt-5.5-codex"), TipFact("Last active", "2026-11-28 13:00 · 2h ago"))
    assert tip.folder == SITE


def test_long_prompts_are_cut_and_whitespace_collapsed() -> None:
    tip = tooltips.recent(recent(prompt_text="a  b\tc " + "x" * 400), EN, NOW, zone=UTC)

    assert len(tip.prompts) == 1
    prompt = tip.prompts[0]
    assert prompt.startswith("a b c x")
    assert len(prompt) == tooltips.MAX_PROMPT_LENGTH + 1
    assert prompt.endswith("…")


def test_a_blank_model_is_left_out_and_without_subscriptions_only_the_agent_is_named() -> None:
    tip = tooltips.recent(recent(model="  ", agent=AgentKind.CODEX, account_id="codex"), EN, NOW, zone=UTC)

    assert tip.subtitle == "Codex"
    assert [fact.label for fact in tip.facts] == ["Last active"]
