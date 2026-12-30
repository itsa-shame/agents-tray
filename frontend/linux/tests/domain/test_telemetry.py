"""The telemetry switches and choices (Domain.Tests/Config/TelemetryChoicesTests.cs)."""

from __future__ import annotations

from agents_toolkit.domain import telemetry
from agents_toolkit.protocol.models import AgentKind


def test_every_switch_is_off_until_it_is_turned_back_on() -> None:
    assert all(telemetry.is_off((), item) for item in telemetry.ALL)
    assert telemetry.switches_for(AgentKind.CLAUDE) == (telemetry.CLAUDE_TELEMETRY, telemetry.CLAUDE_ERROR_REPORTS)
    assert telemetry.switches_for(AgentKind.CODEX) == (telemetry.CODEX_ANALYTICS,)
    assert telemetry.switches_for(AgentKind.ANTIGRAVITY) == ()


def test_a_switch_turned_on_and_off_again_leaves_the_same_choices() -> None:
    on = telemetry.with_switch((), telemetry.CLAUDE_ERROR_REPORTS, off=False)

    assert on == ("claude-error-reports",)
    assert not telemetry.is_off(on, telemetry.CLAUDE_ERROR_REPORTS)
    assert telemetry.with_switch(on, telemetry.CLAUDE_ERROR_REPORTS, off=True) == ()


def test_unknown_and_repeated_ids_are_dropped_and_order_does_not_matter() -> None:
    assert telemetry.create(["codex-analytics", "gemini-usage", "claude-telemetry", "codex-analytics"]) == (
        "claude-telemetry",
        "codex-analytics",
    )
    assert telemetry.equals(["codex-analytics", "claude-telemetry"], ["claude-telemetry", "codex-analytics"])


def test_a_switch_shows_what_the_agent_receives_and_names_its_text() -> None:
    assert telemetry.CLAUDE_TELEMETRY.setting == "DISABLE_TELEMETRY=1"
    assert telemetry.CODEX_ANALYTICS.setting == "-c analytics.enabled=false"
    assert telemetry.CLAUDE_ERROR_REPORTS.label_key == "TelemetryClaudeErrorReports"
