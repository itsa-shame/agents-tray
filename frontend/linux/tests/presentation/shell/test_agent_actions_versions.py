"""The Installations page's actions over a scripted backend (UI/Common/Shell/AgentActions.Versions.cs). The MAUI client
has no tests of them; these cover their behaviour."""

from __future__ import annotations

import asyncio
from datetime import UTC, datetime
from types import MappingProxyType

from agents_tray.presentation.texts import texts_for
from agents_tray.protocol import api
from agents_tray.protocol._wire import from_json, obj, to_json
from agents_tray.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentVersionPref,
    InstallMethod,
    Language,
    LaunchOutcomeFailed,
    ProcessStartSpec,
    SwitchPlanRun,
    VersionChoices,
    VersionList,
    VersionsSnapshot,
)
from presentation.shell.fakes import Params, ScriptedBackend, make_config, make_shell, raises, returns, settle

T = texts_for(Language.EN)
CODEX = AgentInstall(
    agent=AgentKind.CODEX,
    method=InstallMethod.NPM,
    executable="/usr/local/bin/codex",
    version="0.171.0",
    kept_versions=(),
)
CLAUDE = AgentInstall(
    agent=AgentKind.CLAUDE,
    method=InstallMethod.NATIVE,
    executable="/home/user/.local/bin/claude",
    version="2.1.332",
    kept_versions=(),
)
PLAN = SwitchPlanRun(spec=ProcessStartSpec(file_name="npm", arguments=("install", "-g"), environment={}))
FEED = AgentFeed(
    agent=AgentKind.CODEX,
    list=VersionList(versions=("0.171.0", "0.170.0"), latest="0.171.0"),
    fetched_at=datetime(2026, 1, 2, tzinfo=UTC),
)


def _prefs(backend: ScriptedBackend) -> list[tuple[str, AgentVersionPref]]:
    return [
        (str(params["agent"]), from_json(obj(AgentVersionPref), params["pref"]))
        for params in backend.params_of(api.SETTINGS_SET_VERSION_PREF)
    ]


def test_the_page_reads_pass_through_to_the_installations_area() -> None:
    async def scenario() -> None:
        shell = make_shell()
        snapshot = VersionsSnapshot(installs=(), freezes=MappingProxyType({}))
        answers = {
            api.INSTALLATIONS_SNAPSHOT: snapshot,
            api.INSTALLATIONS_FEED: FEED,
            api.INSTALLATIONS_CACHED_FEED: None,
            api.INSTALLATIONS_PLAN_SWITCH: PLAN,
            api.INSTALLATIONS_INSTALL_METHODS: (InstallMethod.NATIVE, InstallMethod.NPM),
            api.INSTALLATIONS_PLAN_INSTALL: PLAN,
            api.INSTALLATIONS_PLAN_UNINSTALL: PLAN,
        }
        for method, value in answers.items():
            shell.backend.answers[method] = returns(value)

        assert await shell.actions.scan_versions(None) == snapshot
        assert await shell.actions.version_feed(None, AgentKind.CODEX, True) == FEED
        assert await shell.actions.cached_version_feed(None, AgentKind.CODEX) is None
        assert await shell.actions.plan_switch(CODEX, "0.170.0") == PLAN
        assert await shell.actions.install_methods(None, AgentKind.CLAUDE) == (InstallMethod.NATIVE, InstallMethod.NPM)
        assert await shell.actions.plan_install(None, AgentKind.CLAUDE, InstallMethod.NATIVE) == PLAN
        assert await shell.actions.plan_uninstall(CODEX) == PLAN

        sent: list[tuple[str, Params]] = shell.backend.calls
        assert sent[1] == (api.INSTALLATIONS_FEED, {"agent": "codex", "refresh": True})
        assert sent[3] == (
            api.INSTALLATIONS_PLAN_SWITCH,
            {"install": to_json(obj(AgentInstall), CODEX), "version": "0.170.0"},
        )
        assert sent[5] == (api.INSTALLATIONS_PLAN_INSTALL, {"agent": "claude", "method": "native"})

    asyncio.run(scenario())


def test_install_opens_a_terminal_and_tells_why_it_did_not_open() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.LAUNCH_INSTALL] = returns(LaunchOutcomeFailed(error="no terminal"))
        shell.actions.install_agent(None, AgentKind.CODEX, InstallMethod.NPM)
        await settle()

        assert shell.backend.calls == [(api.LAUNCH_INSTALL, {"agent": "codex", "method": "npm"})]
        assert shell.dialogs.told() == [(T.launch_error, "no terminal")]

    asyncio.run(scenario())


def test_uninstall_asks_first() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.dialogs.confirm_answer = False
        await shell.actions.uninstall(CODEX)
        shell.dialogs.confirm_answer = True
        await shell.actions.uninstall(CODEX)

        question = shell.dialogs.questions[0]
        assert question.title == T.format_with(T.uninstall_title, "Codex")
        assert question.message == T.format_with(T.uninstall_text, "Codex", CODEX.executable)
        assert question.accept == T.uninstall_confirm
        assert question.cancel == T.cancel
        assert shell.backend.calls == [(api.LAUNCH_UNINSTALL, {"install": to_json(obj(AgentInstall), CODEX)})]

    asyncio.run(scenario())


def test_a_switch_moves_a_pinned_version_along_once_the_terminal_opened() -> None:
    async def scenario() -> None:
        pinned = make_config(versions={AgentKind.CODEX: AgentVersionPref(install=CODEX.executable, pinned="0.171.0")})
        shell = make_shell(pinned)
        shell.actions.switch_version(CODEX, "0.170.0")
        await settle()
        failed = make_shell(pinned)
        failed.backend.answers[api.LAUNCH_SWITCH] = returns(LaunchOutcomeFailed(error="no terminal"))
        failed.actions.switch_version(CODEX, "0.170.0")
        await settle()
        unpinned = make_shell()
        unpinned.actions.switch_version(CODEX, "0.170.0")
        await settle()

        assert shell.backend.params_of(api.LAUNCH_SWITCH) == [
            {"install": to_json(obj(AgentInstall), CODEX), "version": "0.170.0"}
        ]
        assert _prefs(shell.backend) == [("codex", AgentVersionPref(install=CODEX.executable, pinned="0.170.0"))]
        assert _prefs(failed.backend) == []
        assert failed.dialogs.told() == [(T.launch_error, "no terminal")]
        assert unpinned.backend.methods() == [api.LAUNCH_SWITCH]

    asyncio.run(scenario())


def test_pin_version_keeps_a_version_the_semantic_way_or_none() -> None:
    async def scenario() -> None:
        shell = make_shell(make_config(versions={AgentKind.CLAUDE: AgentVersionPref(install=CLAUDE.executable)}))
        shell.actions.pin_version(None, AgentKind.CLAUDE, "v2.1.330")
        await settle()
        shell.actions.pin_version(None, AgentKind.CODEX, "latest")
        await settle()

        assert _prefs(shell.backend) == [
            ("claude", AgentVersionPref(install=CLAUDE.executable, pinned="2.1.330")),
            ("codex", AgentVersionPref(install=None, pinned=None)),
        ]

    asyncio.run(scenario())


def test_apply_freezes_pins_the_tray_install_version_on_a_freeze_and_lets_it_go_on_a_thaw() -> None:
    async def scenario() -> None:
        shell = make_shell(make_config(versions={AgentKind.CLAUDE: AgentVersionPref(pinned="2.1.300")}))
        installs = {
            "codex": AgentInstalls(agent=AgentKind.CODEX, installs=(CODEX,)),
            "claude": AgentInstalls(agent=AgentKind.CLAUDE, installs=(CLAUDE,)),
        }
        shell.backend.answers[api.INSTALLATIONS_SET_FREEZE] = lambda params: installs[str(params["agent"])]
        await shell.actions.apply_freezes(
            VersionChoices(freezes=MappingProxyType({AgentKind.CODEX: True, AgentKind.CLAUDE: False}))
        )
        await settle()

        assert shell.backend.params_of(api.INSTALLATIONS_SET_FREEZE) == [
            {"agent": "codex", "frozen": True},
            {"agent": "claude", "frozen": False},
        ]
        assert _prefs(shell.backend) == [
            ("codex", AgentVersionPref(pinned="0.171.0")),
            ("claude", AgentVersionPref(pinned=None)),
        ]

    asyncio.run(scenario())


def test_a_freeze_that_fails_is_told_and_the_others_still_apply() -> None:
    async def scenario() -> None:
        shell = make_shell()
        failing = raises("not writable")

        def set_freeze(params: Params) -> object:
            if params["agent"] == "codex":
                return failing(params)
            return AgentInstalls(agent=AgentKind.CLAUDE, installs=(CLAUDE,))

        shell.backend.answers[api.INSTALLATIONS_SET_FREEZE] = set_freeze
        await shell.actions.apply_freezes(
            VersionChoices(freezes=MappingProxyType({AgentKind.CODEX: True, AgentKind.CLAUDE: True}))
        )
        await settle()

        assert _prefs(shell.backend) == [("claude", AgentVersionPref(pinned="2.1.332"))]
        assert shell.dialogs.told() == [(T.action_error, "not writable")]

    asyncio.run(scenario())
