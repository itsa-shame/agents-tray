"""The launch methods in the menus and the actions: "Launch in", the outcomes of a method gone or an IDE without the
plugin, the silent helper (TrayMenus.TileLaunch, AgentActions.Methods.cs)."""

from __future__ import annotations

import asyncio
import dataclasses

from agents_toolkit.domain import launch_methods
from agents_toolkit.presentation.menu import MenuCommand, MenuSeparator
from agents_toolkit.presentation.shell import tray_menus
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol import api
from agents_toolkit.protocol.models import (
    AgentKind,
    HelperSilence,
    Language,
    LaunchApp,
    LaunchAppKind,
    LaunchAppsSnapshot,
    LaunchHelperState,
    LaunchOutcomeAppMissing,
    LaunchOutcomeHelperMissing,
    PromptOutcome,
    UntypedPrompt,
)
from presentation.shell.fakes import make_shell, returns, settle

T = texts_for(Language.EN)
APPS = LaunchAppsSnapshot(
    apps=(
        LaunchApp(
            id=launch_methods.LINUX_TERMINAL,
            kind=LaunchAppKind.TERMINAL,
            name="kitty",
            path="/usr/bin/kitty",
            helper=LaunchHelperState.NOT_NEEDED,
        ),
        LaunchApp(
            id="vscode",
            kind=LaunchAppKind.VS_CODE,
            name="Visual Studio Code",
            path="/usr/bin/code",
            helper=LaunchHelperState.INSTALLED,
        ),
        LaunchApp(
            id="webstorm",
            kind=LaunchAppKind.JET_BRAINS,
            name="WebStorm 2026.3",
            path="/opt/webstorm/bin/webstorm",
            helper=LaunchHelperState.MISSING,
        ),
    ),
    system_id=launch_methods.LINUX_TERMINAL,
)


def _texts(menu: tuple[object, ...]) -> list[str]:
    return [entry.text if isinstance(entry, MenuCommand) else "-" for entry in menu]


def test_launch_in_checks_the_tile_s_own_method_and_sends_an_ide_without_the_plugin_to_the_page() -> None:
    methods = launch_methods.with_subscription(launch_methods.NONE, AgentKind.CLAUDE, "work", "vscode")
    chosen: list[str | None] = []
    edited: list[bool] = []

    menu = tray_menus.tile_launch(
        T, APPS, methods, AgentKind.CLAUDE, "work", chosen.append, lambda: edited.append(True)
    )

    assert _texts(menu) == [
        "Default (Terminal (kitty))",
        "-",
        "Terminal (kitty)",
        "Visual Studio Code",
        "WebStorm 2026.3 (plugin needed)",
        "-",
        T.edit_launch_methods,
    ]
    assert isinstance(menu[1], MenuSeparator)
    checked = [entry.text for entry in menu if isinstance(entry, MenuCommand) and entry.is_checked]
    assert checked == ["Visual Studio Code"]
    for entry in menu:
        if isinstance(entry, MenuCommand):
            entry.run()
    assert chosen == [None, launch_methods.LINUX_TERMINAL, "vscode"]
    assert edited == [True, True]


def test_an_ide_without_the_plugin_is_told_with_the_way_to_the_method_page() -> None:
    async def scenario() -> None:
        shell = make_shell()
        opened: list[bool] = []
        shell.actions.open_method_settings = lambda: opened.append(True)
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(
            LaunchOutcomeHelperMissing(app_id="webstorm", name="WebStorm 2026.3")
        )
        shell.actions.new_agent(None)
        await settle()

        question = shell.dialogs.questions[0]
        assert question.title == T.launch_error
        assert question.message == T.format_with(T.helper_missing_text, "WebStorm 2026.3")
        assert question.accept == T.open_method_settings
        assert opened == [True]

    asyncio.run(scenario())


def test_a_prompt_that_was_not_typed_is_offered_to_copy() -> None:
    async def scenario() -> None:
        shell = make_shell()
        copied: list[str] = []
        shell.actions.copy_text = copied.append
        untyped = UntypedPrompt(
            agent=AgentKind.CODEX, account_id="codex", folder="/p", outcome=PromptOutcome.NOT_TYPED, prompt="Fix\nit"
        )
        shell.actions.tell_prompt_not_typed(untyped)
        await settle()
        shell.dialogs.confirm_answer = False
        shell.actions.tell_prompt_not_typed(dataclasses.replace(untyped, outcome=PromptOutcome.NOT_OPENED))
        await settle()

        assert copied == ["Fix\nit"]
        assert [question.message for question in shell.dialogs.questions] == [
            T.format_with(T.prompt_not_typed_text, "Codex", "/p"),
            T.format_with(T.prompt_not_opened_text, "Codex", "/p"),
        ]
        assert shell.dialogs.questions[0].accept == T.copy_prompt

    asyncio.run(scenario())


def test_a_method_gone_is_named_from_the_apps_and_a_silent_helper_is_told() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.dialogs.confirm_answer = False
        shell.backend.answers[api.LAUNCH_LAUNCH] = returns(LaunchOutcomeAppMissing(app_id="vscode"))
        shell.backend.answers[api.LAUNCH_APPS] = returns(APPS)
        shell.actions.new_agent(None)
        await settle()

        assert shell.dialogs.questions[0].message == T.format_with(T.app_missing_text, "Visual Studio Code")

        shell.actions.tell_helper_silent(HelperSilence(app_id="webstorm", folder="/home/user/site"), APPS)
        await settle()

        assert shell.dialogs.told() == [(T.launch_error, T.format_with(T.helper_silent_text, "WebStorm 2026.3"))]

    asyncio.run(scenario())
