"""The tiles' launch method: the app of each subscription and its tooltip line (CardViewModel.AccountRows)."""

from __future__ import annotations

import dataclasses

from agents_toolkit.domain import launch_methods
from agents_toolkit.presentation.card.view_model_tiles import account_rows
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentKind,
    Language,
    LaunchApp,
    LaunchAppKind,
    LaunchAppsSnapshot,
    LaunchHelperState,
)
from presentation.card.fakes import FakeState, snapshot

T = texts_for(Language.EN)
KITTY = LaunchApp(
    id=launch_methods.LINUX_TERMINAL,
    kind=LaunchAppKind.TERMINAL,
    name="kitty",
    path="/usr/bin/kitty",
    helper=LaunchHelperState.NOT_NEEDED,
)
CODE = LaunchApp(
    id="vscode",
    kind=LaunchAppKind.VS_CODE,
    name="Visual Studio Code",
    path="/usr/bin/code",
    helper=LaunchHelperState.INSTALLED,
)
APPS = LaunchAppsSnapshot(apps=(KITTY, CODE), system_id=launch_methods.LINUX_TERMINAL)


def test_a_tile_shows_its_own_method_else_the_default_else_the_system_terminal() -> None:
    state = FakeState()
    main = account_rows(snapshot(), state, T, False, APPS)[0]

    assert main.launch_app == KITTY
    assert main.launch_tip == "Starts in: Terminal (kitty)"
    assert main.tooltip.endswith("\nStarts in: Terminal (kitty)")

    methods = launch_methods.with_subscription(launch_methods.NONE, AgentKind.CLAUDE, main.id, "vscode")
    own = account_rows(
        snapshot(), FakeState(config=dataclasses.replace(state.config, launch_methods=methods)), T, False, APPS
    )
    assert own[0].launch_app == CODE


def test_no_icon_while_the_apps_are_not_known_or_the_chosen_app_is_gone() -> None:
    state = FakeState()
    assert account_rows(snapshot(), state, T, False)[0].launch_app is None

    gone = launch_methods.with_default(launch_methods.NONE, "wezterm")
    row = account_rows(
        snapshot(), FakeState(config=dataclasses.replace(state.config, launch_methods=gone)), T, False, APPS
    )[0]
    assert row.launch_app is None and row.launch_tip == ""
