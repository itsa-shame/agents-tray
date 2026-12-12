"""The machines' and folders' actions (the Windows client's Common/Shell/AgentActions.Machines.cs, .Folders.cs and the
R7 parts of AgentActions.cs): rename, remove, cancel, the probe's login never logged with its password, the key file
picker, a folder picked, reviewed and mapped, unmapped keeping or deleting its copy, patterns refused, a tile whose
server cannot be reached, a server's sign-in, default and version choices."""

from __future__ import annotations

import asyncio
import dataclasses
import logging

import pytest

from agents_tray.domain import accounts
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol import api
from agents_tray.protocol.models import (
    Account,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentVersionPref,
    CrlfFacts,
    DefaultChoice,
    FolderActivity,
    FolderAnswers,
    FolderKeep,
    FolderMapOutcomeMapped,
    FolderMapOutcomeRefused,
    FolderMapOutcomeReview,
    FolderRefusal,
    FolderResolution,
    FolderReview,
    FolderState,
    InstallMethod,
    Language,
    LineEndingChoice,
    Machine,
    MachineProgress,
    PublishedState,
    ServerSettings,
    SettingsDraft,
    SetupAuth,
    SetupLogin,
    SetupStep,
    StepState,
    VersionChoices,
)
from agents_tray.protocol.rpc import BackendErrorCode
from presentation.shell.fakes import (
    CARD,
    NOW,
    SETTINGS,
    Shell,
    make_accounts,
    make_shell,
    raises,
    returns,
    settle,
    tile,
)

T = texts_for(Language.EN)
SERVER = "build-box"
BUILD_BOX = Machine(id=SERVER, name="build box")
SITE = "/home/user/Projects/site"
COPY = "/home/agents-tray/projects/site-0a1b2c3d"
REVIEW = FolderReview(
    machine_id=SERVER, local_folder=SITE, repository=True, crlf=CrlfFacts(files=12, uncommitted=False)
)
ANSWERS = FolderAnswers(ignores=("*.tmp",), line_endings=LineEndingChoice.LF)
MAPPING = FolderState(machine_id=SERVER, local_folder=SITE, server_folder=COPY, activity=FolderActivity.IN_STEP)
SERVER_MAIN = Account(
    id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=SERVER
)


def server_shell() -> Shell:
    state = make_accounts()
    return make_shell(accounts_state=dataclasses.replace(state, accounts=(*state.accounts, SERVER_MAIN)))


# Machines


def test_a_rename_refused_by_the_backend_reads_as_the_name_rule_and_other_failures_as_errors() -> None:
    async def scenario() -> None:
        shell = make_shell()
        assert await shell.actions.rename_machine(SERVER, "builder") is None
        shell.backend.answers[api.MACHINES_RENAME] = raises("name", BackendErrorCode.INVALID_ARGUMENT)
        assert await shell.actions.rename_machine(SERVER, "") == T.machine_name_invalid
        shell.backend.answers[api.MACHINES_RENAME] = raises("disk full", BackendErrorCode.STORAGE)
        assert await shell.actions.rename_machine(SERVER, "builder") == f"{T.action_error}: disk full"

        assert shell.backend.params_of(api.MACHINES_RENAME)[0] == {"machineId": SERVER, "name": "builder"}

    asyncio.run(scenario())


def test_remove_asks_first_and_says_nothing_on_the_server_changes() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.dialogs.confirm_answer = False
        await shell.actions.remove_machine(BUILD_BOX)
        shell.dialogs.confirm_answer = True
        await shell.actions.remove_machine(BUILD_BOX)
        shell.backend.answers[api.MACHINES_REMOVE] = raises("backend gone")
        await shell.actions.remove_machine(BUILD_BOX)

        question = shell.dialogs.questions[0]
        assert (question.title, question.message, question.accept) == (
            "Remove build box?",
            T.remove_machine_text,
            T.remove_machine_confirm,
        )
        assert question.held
        assert shell.backend.params_of(api.MACHINES_REMOVE) == [{"machineId": SERVER}, {"machineId": SERVER}]
        assert shell.dialogs.told() == [(T.action_error, "backend gone")]

    asyncio.run(scenario())


def test_a_cancel_the_backend_cannot_take_is_false_and_an_unneeded_session_ends() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.MACHINES_CANCEL] = returns(True)
        assert await shell.actions.cancel_run("add-1")
        shell.backend.answers[api.MACHINES_CANCEL] = raises("gone")
        assert not await shell.actions.cancel_run("add-1")
        shell.backend.answers[api.MACHINES_END_SESSION] = raises("gone")
        shell.actions.end_session("session-1")
        await settle()

        assert shell.backend.params_of(api.MACHINES_END_SESSION) == [{"session": "session-1"}]
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_the_probe_s_login_is_logged_without_its_password(caplog: pytest.LogCaptureFixture) -> None:
    async def scenario() -> None:
        shell = make_shell()
        login = SetupLogin(address="203.0.113.10", port=22, user="admin", auth=SetupAuth.PASSWORD, password="s3cret!")
        with caplog.at_level(logging.INFO):
            await shell.actions.probe(login)

        (sent,) = shell.backend.params_of(api.MACHINES_PROBE)
        assert sent["login"] == {
            "address": "203.0.113.10",
            "port": 22,
            "user": "admin",
            "auth": "password",
            "password": "s3cret!",
        }
        assert "s3cret!" not in caplog.text
        assert "(hidden)" in caplog.text

    asyncio.run(scenario())


def test_this_build_is_the_backend_s_and_progress_is_handed_on() -> None:
    shell = make_shell()
    heard: list[MachineProgress] = []
    shell.actions.progress.connect(heard.append)
    progress = MachineProgress(run="add-1", step=SetupStep.PACKAGES, state=StepState.RUNNING, output="Reading lists…")

    shell.actions.report_progress(progress)

    assert heard == [progress]
    assert shell.actions.this_build == "?"


def test_the_key_file_picker_belongs_to_the_picker_owner_and_holds_the_card_open() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.platform.file_answer = "/home/user/.ssh/id_ed25519"

        assert await shell.actions.pick_key_file() == "/home/user/.ssh/id_ed25519"
        assert shell.platform.file_picks == [(SETTINGS, True)]
        assert await make_shell(picker_owner=None).actions.pick_key_file() is None

    asyncio.run(scenario())


def test_the_add_machine_and_clean_windows_open_through_the_controller_s_callables() -> None:
    shell = make_shell()
    opened: list[str] = []
    shell.actions.open_add_machine_window = lambda: opened.append("add")
    shell.actions.open_clean_window = lambda machine: opened.append("clean " + machine.id)

    shell.actions.open_add_machine()
    shell.actions.open_clean(BUILD_BOX)

    assert opened == ["add", "clean build-box"]


# Folders


class Reviews:
    def __init__(self, shell: Shell, answer: FolderAnswers | None) -> None:
        self.seen: list[tuple[FolderReview, bool]] = []
        self._answer = answer
        shell.actions.review_folder = self._review

    async def _review(self, review: FolderReview, for_launch: bool) -> FolderAnswers | None:
        self.seen.append((review, for_launch))
        await asyncio.sleep(0)
        return self._answer


def test_a_picked_folder_is_reviewed_then_mapped_with_the_answers() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.platform.pick_answer = SITE
        reviews = Reviews(shell, ANSWERS)
        answers = iter((FolderMapOutcomeReview(folder=REVIEW), FolderMapOutcomeMapped(folder=MAPPING)))
        shell.backend.answers[api.FOLDERS_MAP] = lambda _: next(answers)

        await shell.actions.map_folder(SERVER)

        first, second = shell.backend.params_of(api.FOLDERS_MAP)
        assert first == {"machineId": SERVER, "folder": SITE}
        assert second == {"machineId": SERVER, "folder": SITE, "answers": {"ignores": ["*.tmp"], "lineEndings": "lf"}}
        assert reviews.seen == [(REVIEW, False)]
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_a_cancelled_pick_or_review_maps_nothing_and_a_refusal_is_worded() -> None:
    async def scenario() -> None:
        shell = make_shell()
        Reviews(shell, None)
        await shell.actions.map_folder(SERVER)
        shell.platform.pick_answer = SITE
        shell.backend.answers[api.FOLDERS_MAP] = returns(FolderMapOutcomeReview(folder=REVIEW))
        await shell.actions.map_folder(SERVER)
        assert len(shell.backend.params_of(api.FOLDERS_MAP)) == 1

        Reviews(shell, ANSWERS)
        refusal = FolderMapOutcomeRefused(reason=FolderRefusal.UNCOMMITTED_CHANGES, detail="")
        answers = iter((FolderMapOutcomeReview(folder=REVIEW), refusal))
        shell.backend.answers[api.FOLDERS_MAP] = lambda _: next(answers)
        await shell.actions.map_folder(SERVER)
        shell.backend.answers[api.FOLDERS_MAP] = raises(
            "build-box is not connected", BackendErrorCode.MACHINE_UNAVAILABLE
        )
        await shell.actions.map_folder(SERVER)

        assert shell.dialogs.told() == [
            (T.action_error, T.refusal_uncommitted_changes),
            (T.action_error, "build-box is not connected"),
        ]

    asyncio.run(scenario())


def test_unmap_asks_to_keep_or_delete_the_copy_naming_the_server() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.actions.name_of_machine = lambda machine_id: "build box" if machine_id == SERVER else ""
        for answer in (None, T.unmap_keep_copy, T.unmap_delete_copy):
            shell.dialogs.choose_answer = answer
            await shell.actions.unmap_folder(MAPPING)

        question = shell.dialogs.questions[0]
        assert (question.title, question.message) == (
            T.format_with(T.unmap_title, "site"),
            T.format_with(T.unmap_text, "build box"),
        )
        assert (question.destruction, question.buttons, question.cancel) == (
            T.unmap_delete_copy,
            (T.unmap_keep_copy,),
            T.cancel,
        )
        assert shell.backend.params_of(api.FOLDERS_UNMAP) == [
            {"machineId": SERVER, "folder": SITE, "deleteCopy": False},
            {"machineId": SERVER, "folder": SITE, "deleteCopy": True},
        ]

    asyncio.run(scenario())


def test_patterns_the_backend_refuses_are_worded_on_the_page() -> None:
    async def scenario() -> None:
        shell = make_shell()
        assert await shell.actions.set_folder_ignores(MAPPING, ["*.log"]) is None
        shell.backend.answers[api.FOLDERS_SET_IGNORES] = raises("[broken", BackendErrorCode.INVALID_ARGUMENT)
        assert await shell.actions.set_folder_ignores(MAPPING, ["[broken"]) == "Not a pattern: [broken"
        shell.backend.answers[api.FOLDERS_SET_IGNORES] = raises("gone")
        assert await shell.actions.set_folder_ignores(MAPPING, ["*.log"]) == f"{T.action_error}: gone"

        assert shell.backend.params_of(api.FOLDERS_SET_IGNORES)[0] == {
            "machineId": SERVER,
            "folder": SITE,
            "ignores": ["*.log"],
        }
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_resolve_and_sync_now_name_the_mapping_and_tell_a_failure() -> None:
    async def scenario() -> None:
        shell = make_shell()
        resolution = FolderResolution(keep=FolderKeep.SERVER, ref="refs/heads/main")
        await shell.actions.resolve_folder(MAPPING, resolution)
        shell.backend.answers[api.FOLDERS_EXCHANGE] = raises("build-box is not connected")
        await shell.actions.exchange_folder(MAPPING)

        assert shell.backend.params_of(api.FOLDERS_RESOLVE) == [
            {"machineId": SERVER, "folder": SITE, "resolution": {"keep": "server", "ref": "refs/heads/main"}}
        ]
        assert shell.backend.params_of(api.FOLDERS_EXCHANGE) == [{"machineId": SERVER, "folder": SITE}]
        assert shell.dialogs.told() == [(T.action_error, "build-box is not connected")]

    asyncio.run(scenario())


# The card's and the settings' calls on a server


def test_new_agent_on_a_tile_whose_server_cannot_be_reached_says_why_and_starts_nothing() -> None:
    async def scenario() -> None:
        shell = server_shell()
        unavailable = dataclasses.replace(
            tile(accounts.MAIN_ID, name="Main"),
            machine_id=SERVER,
            is_available=False,
            unavailable_text="build box is not connected: unreachable",
        )
        shell.actions.new_agent_on(unavailable, SITE)
        await settle()

        assert shell.backend.launched() == []
        assert shell.dialogs.told() == [(T.launch_error, "build box is not connected: unreachable")]
        assert shell.dialogs.alerts[0].owner == CARD

    asyncio.run(scenario())


def test_a_server_s_sign_in_setup_token_and_subscriptions_name_the_server() -> None:
    async def scenario() -> None:
        shell = server_shell()
        shell.actions.sign_in(SERVER, AgentKind.CODEX)
        shell.actions.open_setup_token(SERVER)
        await shell.actions.rename_account(SERVER, accounts.MAIN_ID, "Server")
        await shell.actions.add_account(SERVER, "Team", "sk-ant-token")
        await settle()

        (request,) = shell.backend.launched()
        assert (request.machine_id, request.agent, request.sign_in) == (SERVER, AgentKind.CODEX, True)
        assert shell.backend.params_of(api.LAUNCH_SETUP_TOKEN) == [{"machineId": SERVER}]
        assert shell.backend.params_of(api.SUBSCRIPTIONS_RENAME)[0]["machineId"] == SERVER
        assert shell.backend.params_of(api.SUBSCRIPTIONS_ADD_WITH_TOKEN)[0]["machineId"] == SERVER

    asyncio.run(scenario())


def test_a_drafted_server_default_is_set_on_that_server() -> None:
    async def scenario() -> None:
        shell = server_shell()
        shell.actions.apply_settings(SettingsDraft(default=DefaultChoice(id="build-box/main", agent=AgentKind.CLAUDE)))
        await settle()

        assert shell.backend.params_of(api.SUBSCRIPTIONS_SET_DEFAULT) == [{"machineId": SERVER, "id": "main"}]

    asyncio.run(scenario())


def test_a_server_s_version_choices_are_saved_and_frozen_there() -> None:
    async def scenario() -> None:
        shell = server_shell()
        server_settings = ServerSettings(
            machine_id=SERVER,
            launch_configs={},
            versions={AgentKind.CLAUDE: AgentVersionPref(install=None, pinned=None)},
        )
        shell.backend.state.publish(
            PublishedState(
                config=shell.backend.state.config, accounts=shell.backend.state.accounts, servers=(server_settings,)
            )
        )
        claude = "/home/agents-tray/.local/bin/claude"
        install = AgentInstall(
            agent=AgentKind.CLAUDE, method=InstallMethod.NATIVE, executable=claude, version="2.1.346", kept_versions=()
        )
        shell.backend.answers[api.INSTALLATIONS_SET_FREEZE] = returns(
            AgentInstalls(agent=AgentKind.CLAUDE, installs=(install,), machine_id=SERVER)
        )
        choices = VersionChoices(installs={AgentKind.CLAUDE: claude}, freezes={AgentKind.CLAUDE: True})

        await shell.actions.apply_server_versions(SERVER, choices)

        assert shell.backend.params_of(api.INSTALLATIONS_SET_FREEZE) == [
            {"machineId": SERVER, "agent": "claude", "frozen": True}
        ]
        prefs = shell.backend.params_of(api.SETTINGS_SET_VERSION_PREF)
        assert [params["machineId"] for params in prefs] == [SERVER, SERVER]
        assert prefs[0]["pref"] == {"install": claude}
        assert prefs[1]["pref"] == {"pinned": "2.1.346"}

    asyncio.run(scenario())
