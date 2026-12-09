"""An agent's launch tells its id once it started, for "New agent"'s busy look (AgentActions.Launch's LaunchStarted)."""

from __future__ import annotations

import asyncio

from agents_tray.presentation.texts import texts_for
from agents_tray.protocol import api
from agents_tray.protocol.models import AgentKind, Language, LaunchOutcomeFailed, LaunchOutcomeStarted
from presentation.shell.fakes import make_shell, raises, recent_row, returns, settle

T = texts_for(Language.EN)
LAUNCH = "0123456789abcdef0123456789abcdef"


def test_a_started_agent_is_told_by_its_launch_id() -> None:
    async def scenario() -> None:
        shell = make_shell()
        started: list[str] = []
        shell.actions.launch_started.connect(started.append)
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(LaunchOutcomeStarted(launch_id=LAUNCH))

        shell.actions.new_agent(None)
        shell.actions.resume(recent_row(AgentKind.CLAUDE, None))
        await settle()

        assert started == [LAUNCH, LAUNCH]
        assert shell.dialogs.told() == []

    asyncio.run(scenario())


def test_an_ide_that_needs_a_restart_keeps_the_launch_waiting_and_says_so() -> None:
    async def scenario() -> None:
        shell = make_shell()
        started: list[str] = []
        shell.actions.launch_started.connect(started.append)
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(
            LaunchOutcomeStarted(launch_id=LAUNCH, restart_ide="WebStorm 2026.3")
        )

        shell.actions.new_agent(None)
        await settle()

        assert started == [LAUNCH]  # still waited on: the agent opens once the IDE is back
        assert shell.dialogs.told() == [(T.format_with(T.restart_ide_text, "WebStorm 2026.3"), "")]
        assert "WebStorm 2026.3" in shell.dialogs.told()[0][0]

    asyncio.run(scenario())


def test_a_start_without_an_id_or_a_failure_tells_no_launch() -> None:
    async def scenario() -> None:
        shell = make_shell()
        started: list[str] = []
        shell.actions.launch_started.connect(started.append)

        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(LaunchOutcomeStarted())
        shell.actions.new_agent(None)
        await settle()
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(LaunchOutcomeFailed(error="kitty not found"))
        shell.actions.new_agent(None)
        await settle()
        shell.backend.answers[api.LAUNCH_LAUNCH] = raises("gone")
        shell.actions.new_agent(None)
        await settle()

        assert started == []
        assert shell.dialogs.told() == [(T.launch_error, "kitty not found"), (T.launch_error, "gone")]

    asyncio.run(scenario())
