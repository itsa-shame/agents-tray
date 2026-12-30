"""Cleaning a server (the Windows client's CleanMachineViewModelTests.cs): every kind of data ticked, the button names
the server, unticking says what stays, the kept packages named, a failure told."""

from __future__ import annotations

import asyncio

from agents_toolkit.presentation.machines import run_steps
from agents_toolkit.presentation.machines.clean_view_model import CleanMachineViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    CleanData,
    Language,
    MachineProgress,
    MachineRunOutcome,
    SetupFailure,
    SetupFailureReason,
    SetupStep,
    StepState,
)
from presentation.machines.fakes import FakeMachineActions, turn

EN = texts_for(Language.EN)


def test_every_kind_of_data_is_ticked_and_the_button_names_the_server() -> None:
    clean = CleanMachineViewModel(FakeMachineActions(), EN, "build box", "build-box", None)

    assert clean.sign_ins and clean.transcripts and clean.projects
    assert clean.removes_account
    assert not clean.keeps_some
    assert clean.button_text == "Clean build box"
    assert "build box" in clean.intro


def test_unticking_says_what_stays_and_the_clean_sends_what_is_ticked() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        clean = CleanMachineViewModel(actions, EN, "build box", "build-box", None)
        clean.toggle_sign_ins()

        assert clean.keeps_some
        clean.clean()

        assert actions.cleans == [("build-box", None, CleanData(sign_ins=False, transcripts=True, projects=True))]
        assert not clean.is_choosing
        assert clean.result_text == "build box is clean. The tray has forgotten it."

    asyncio.run(scenario())


def test_packages_kept_for_something_else_are_named() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        clean = CleanMachineViewModel(actions, EN, "build box", None, "session-1")
        cleaned: list[None] = []
        clean.cleaned.connect(lambda: cleaned.append(None))

        clean.clean()
        assert clean.run.is_running
        actions.run.set_result(MachineRunOutcome(kept_packages=("git", "curl")))
        await turn()

        assert clean.kept_text == "Kept, because something else needs them: git, curl"
        assert clean.result_text == EN.clean_done_continue
        assert len(cleaned) == 1

    asyncio.run(scenario())


def test_a_failed_clean_is_told_and_raises_no_cleaned() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        clean = CleanMachineViewModel(actions, EN, "build box", "build-box", None)
        cleaned: list[None] = []
        clean.cleaned.connect(lambda: cleaned.append(None))

        clean.clean()
        failure = SetupFailure(reason=SetupFailureReason.HELPER_REFUSED, detail="sudo: a password is required")
        actions.run.set_result(MachineRunOutcome(failure=failure, kept_packages=()))
        await turn()

        assert cleaned == []
        assert clean.run.failure_title == EN.failure_text(SetupFailureReason.HELPER_REFUSED)
        assert clean.result_text == ""

    asyncio.run(scenario())


def test_a_detached_clean_follows_no_more_reports() -> None:
    actions = FakeMachineActions()
    clean = CleanMachineViewModel(actions, EN, "build box", "build-box", None)
    clean.run.start("clean-1", run_steps.clean())

    clean.detach()
    actions.report(MachineProgress(run="clean-1", step=SetupStep.CLEAN, state=StepState.DONE))

    assert clean.run.rows[0].is_waiting
