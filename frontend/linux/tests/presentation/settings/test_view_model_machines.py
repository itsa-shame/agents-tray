"""The settings with a stored server (the Windows client's SettingsViewModel.Machines.cs, .Subscriptions.cs and
.Versions.cs of R7): the machine select on Subscriptions and Installations, every call naming the machine shown, a
server that is not connected noted, a server's version choices drafted apart and written there by OK / Apply, the
default subscription drafted by its key, the settings opened on a machine or a folder."""

from __future__ import annotations

from datetime import UTC, datetime

from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.protocol.models import (
    LOCAL_MACHINE_ID,
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    FolderActivity,
    FolderState,
    FreezeState,
    InstallMethod,
    Machine,
    MachineConnection,
    MachineConnectionState,
    ServerProblem,
    ServerScan,
    SshEndpoint,
    VersionChoices,
    VersionList,
    VersionsSnapshot,
)
from presentation.settings.settings_fakes import (
    MAIN,
    NOW,
    WORK,
    FakeSettingsActions,
    Opened,
    open_settings,
    run,
    settle,
    show,
    tile,
)

SERVER = "build-box"
SINCE = datetime(2026, 11, 17, 11, 0, tzinfo=UTC)
HERE = Machine(id=LOCAL_MACHINE_ID, name="workstation")
ENDPOINT = SshEndpoint(address="203.0.113.10", port=22, user="agents-tray")
CONNECTED = Machine(
    id=SERVER,
    name="build box",
    endpoint=ENDPOINT,
    connection=MachineConnection(state=MachineConnectionState.CONNECTED, since=SINCE),
)
UNREACHABLE = Machine(
    id=SERVER,
    name="build box",
    endpoint=ENDPOINT,
    connection=MachineConnection(
        state=MachineConnectionState.UNREACHABLE, since=SINCE, problem=ServerProblem.UNREACHABLE
    ),
)
SERVER_MAIN = tile("main", "Main", machine_id=SERVER, machine_name="build box", can_remove=False, plan_name="Pro")
SERVER_CODEX = tile("codex", "Main", AgentKind.CODEX, machine_id=SERVER, machine_name="build box", can_remove=False)
SERVER_SCAN = ServerScan(machine_id=SERVER, read_at=NOW, installed=(AgentKind.CLAUDE, AgentKind.CODEX))
SERVER_CLAUDE = "/home/agents-tray/.local/bin/claude"
SERVER_INSTALLS = VersionsSnapshot(
    installs=(
        AgentInstalls(
            agent=AgentKind.CLAUDE,
            installs=(
                AgentInstall(
                    agent=AgentKind.CLAUDE,
                    method=InstallMethod.NATIVE,
                    executable=SERVER_CLAUDE,
                    version="2.1.346",
                    kept_versions=(),
                    machine_id=SERVER,
                ),
            ),
            machine_id=SERVER,
        ),
    ),
    freezes={AgentKind.CLAUDE: FreezeState(is_frozen=False, places=("/home/agents-tray/.claude/settings.json",))},
)
SERVER_FEED = AgentFeed(
    agent=AgentKind.CLAUDE,
    list=VersionList(versions=("2.1.346", "2.1.332"), latest="2.1.346", stable="2.1.332"),
    fetched_at=NOW,
)


def server_actions() -> FakeSettingsActions:
    return FakeSettingsActions(
        snapshot=SERVER_INSTALLS,
        feeds={AgentKind.CLAUDE: SERVER_FEED},
        methods={AgentKind.CODEX: (InstallMethod.NPM,)},
    )


def with_server(server: Machine = CONNECTED, fake: FakeSettingsActions | None = None) -> Opened:
    opened = open_settings(fake if fake is not None else server_actions())
    opened.view_model.show_machines((HERE, server))
    show(opened, tiles=(MAIN, WORK, SERVER_MAIN, SERVER_CODEX), servers=(SERVER_SCAN,))
    return opened


def test_the_machine_select_shows_only_once_a_server_is_stored() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert not view_model.has_servers

        view_model.show_machines((HERE, CONNECTED))

        assert view_model.has_servers
        assert [(option.value, option.text) for option in view_model.machine_options] == [
            (LOCAL_MACHINE_ID, "This computer (workstation)"),
            (SERVER, "build box"),
        ]
        assert view_model.selected_subscriptions_machine == LOCAL_MACHINE_ID
        assert [row.id for row in view_model.rows] == ["main", "work"]

    run(scenario)


def test_a_server_s_subscriptions_are_listed_and_changed_on_that_server() -> None:
    async def scenario() -> None:
        opened = with_server()
        view_model = opened.view_model
        view_model.choose_subscriptions_machine(SERVER)

        assert view_model.selected_subscriptions_machine == SERVER
        assert [option.value for option in view_model.agent_type_options] == [AgentKind.CLAUDE, AgentKind.CODEX]
        assert [(row.id, row.plan) for row in view_model.rows] == [("build-box/main", "Pro")]
        assert not view_model.has_subscriptions_machine_note

        view_model.start_rename("build-box/main")
        assert view_model.rows[0].editor is not None
        view_model.rows[0].editor.name = "Server"
        view_model.rows[0].editor.save()
        await settle()
        view_model.add_row()
        view_model.add.name = "Team"
        view_model.add.token = "sk-ant-token"
        view_model.add.get_token()
        view_model.add.confirm()
        await settle()

        assert opened.actions.named("rename_account") == [(SERVER, "main", "Server")]
        assert opened.actions.named("open_setup_token") == [(SERVER,)]
        assert opened.actions.named("add_account") == [(SERVER, "Team", "sk-ant-token")]

    run(scenario)


def test_signing_in_a_server_s_agent_names_the_server() -> None:
    async def scenario() -> None:
        opened = with_server()
        view_model = opened.view_model
        view_model.choose_subscriptions_machine(SERVER)
        view_model.choose_agent_type(AgentKind.CODEX)

        assert [row.id for row in view_model.rows] == ["build-box/codex"]
        view_model.choose_subscriptions_machine(LOCAL_MACHINE_ID)
        assert [row.id for row in view_model.rows] == ["main", "work"]

    run(scenario)


def test_a_server_s_agent_is_signed_in_only_when_the_server_s_scan_says_so() -> None:
    """A server's accounts carry every agent's main subscription, signed in or not: its tile does not count, the
    server's part of the scan does."""

    async def scenario() -> None:
        fake = server_actions()
        opened = with_server(fake=fake)
        view_model = opened.view_model
        view_model.choose_subscriptions_machine(SERVER)
        view_model.choose_agent_type(AgentKind.CODEX)

        assert view_model.add_tip == "Sign in"
        view_model.add_row()
        await settle()
        assert fake.named("sign_in") == [(SERVER, AgentKind.CODEX)]
        assert not view_model.show_folder_add_form

        signed_in = ServerScan(
            machine_id=SERVER, read_at=NOW, installed=(AgentKind.CLAUDE, AgentKind.CODEX), signed_in=(AgentKind.CODEX,)
        )
        show(opened, tiles=(MAIN, WORK, SERVER_MAIN, SERVER_CODEX), servers=(signed_in,))
        assert view_model.add_tip == "Add Codex subscription"

    run(scenario)


def test_a_server_that_is_not_connected_shows_its_last_subscriptions_with_a_note() -> None:
    async def scenario() -> None:
        opened = with_server(UNREACHABLE)
        view_model = opened.view_model
        view_model.choose_subscriptions_machine(SERVER)

        assert [row.id for row in view_model.rows] == ["build-box/main"]
        assert view_model.has_subscriptions_machine_note
        assert view_model.subscriptions_machine_note.startswith("build box is not connected")

    run(scenario)


def test_the_default_is_drafted_by_its_subscription_key() -> None:
    async def scenario() -> None:
        opened = with_server()
        view_model = opened.view_model
        view_model.choose_subscriptions_machine(SERVER)
        view_model.choose_default("build-box/main")

        assert view_model.can_apply
        assert [row.is_default for row in view_model.rows] == [True]
        view_model.apply_draft()

        (draft,) = opened.actions.applied
        assert draft.default is not None
        assert (draft.default.id, draft.default.agent) == ("build-box/main", AgentKind.CLAUDE)

    run(scenario)


def test_the_installations_page_reads_and_installs_on_the_server_shown() -> None:
    async def scenario() -> None:
        fake = server_actions()
        opened = with_server(fake=fake)
        view_model = opened.view_model
        view_model.show_page(SettingsPageId.VERSIONS, SERVER)
        await settle()

        assert view_model.is_versions_page
        assert view_model.selected_version_machine == SERVER
        assert view_model.installs_field_text == "Found on build box:"
        assert (SERVER,) in fake.named("scan_versions")
        assert [row.executable for row in view_model.install_rows] == [SERVER_CLAUDE]

        view_model.choose_version_agent(AgentKind.CODEX)
        await settle()
        view_model.install_agent()

        assert (SERVER, AgentKind.CODEX) in fake.named("install_methods")

    run(scenario)


def test_a_server_s_version_choices_are_drafted_apart_and_written_there() -> None:
    async def scenario() -> None:
        fake = server_actions()
        opened = with_server(fake=fake)
        view_model = opened.view_model
        view_model.show_page(SettingsPageId.VERSIONS, SERVER)
        await settle()

        view_model.toggle_freeze()

        assert view_model.can_apply
        view_model.apply_draft()
        await settle()

        assert fake.applied == []
        assert fake.named("apply_server_versions") == [
            (SERVER, VersionChoices(installs={}, freezes={AgentKind.CLAUDE: True}))
        ]
        assert not view_model.can_apply

    run(scenario)


def test_closing_drops_a_server_s_drafted_choices() -> None:
    async def scenario() -> None:
        fake = server_actions()
        opened = with_server(fake=fake)
        view_model = opened.view_model
        view_model.show_page(SettingsPageId.VERSIONS, SERVER)
        await settle()
        view_model.toggle_freeze()

        view_model.closed()

        assert not view_model.can_apply

    run(scenario)


def test_the_installations_page_of_a_server_that_is_not_connected_says_why() -> None:
    async def scenario() -> None:
        opened = with_server(UNREACHABLE)
        view_model = opened.view_model
        view_model.show_page(SettingsPageId.VERSIONS, SERVER)
        await settle()

        assert view_model.has_versions_machine_note
        assert view_model.versions_machine_note.startswith("build box is not connected")

    run(scenario)


def test_the_settings_open_on_a_machine_and_on_a_folder() -> None:
    async def scenario() -> None:
        opened = with_server()
        view_model = opened.view_model
        view_model.show_page(SettingsPageId.MACHINES, SERVER)

        assert view_model.is_machines_page
        assert view_model.machines.selected.id == SERVER

        folder = FolderState(
            machine_id=SERVER,
            local_folder="/home/user/Projects/site",
            server_folder="/home/agents-tray/projects/site-0a1b2c3d",
            activity=FolderActivity.IN_STEP,
        )
        view_model.show_folders((folder,))
        view_model.show_page(SettingsPageId.LANGUAGE)
        view_model.show_folder(SERVER, folder.local_folder)

        assert view_model.is_machines_page
        assert view_model.machines.folder_details.folder == folder

    run(scenario)


def test_the_tiles_and_method_pages_list_a_server_s_subscriptions_by_key() -> None:
    async def scenario() -> None:
        opened = with_server()
        view_model = opened.view_model

        assert [(row.id, row.name) for row in view_model.tile_rows][2:] == [
            ("build-box/main", "Main (build box)"),
            ("build-box/codex", "Main (build box)"),
        ]
        assert ("claude:build-box/main", "Claude · Main (build box)") in [
            (option.value, option.text) for option in view_model.method_scope_options
        ]

    run(scenario)
