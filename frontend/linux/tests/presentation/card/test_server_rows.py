"""A server's tile and session rows, Recent's server rows, and the card's servers: a tile faint while its machine
cannot be reached, a detached row attaching, a launch's first copy on its tile (the Windows client's
Card/ServerRowsTests.cs, CardViewModel.Machines.cs; docs/remote-agents/ui.md, The card)."""

from __future__ import annotations

import asyncio
import dataclasses
from datetime import timedelta

import pytest

from agents_toolkit.domain import accounts
from agents_toolkit.presentation.card import card_rows
from agents_toolkit.presentation.card.recent_places import NONE, RecentPlaces
from agents_toolkit.presentation.card.view_model import CardViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    Account,
    ActiveSession,
    AgentKind,
    FolderActivity,
    FolderConflict,
    FolderConflictKind,
    FolderEntryKind,
    FolderProgress,
    FolderSide,
    FolderState,
    Language,
    LaunchRequest,
    Machine,
    MachineConnection,
    MachineConnectionState,
    RecentSession,
    ServerProblem,
    ServerScan,
    SessionsSnapshot,
    SshEndpoint,
)
from presentation.card.fakes import NOW, FakeActions, FakeSettings, FakeState, active_session, snapshot

EN = texts_for(Language.EN)
BOX = "build-box"
COPY = "/home/agents-toolkit/projects/api-2"
LOCAL = "/home/user/Projects/api"
ENDPOINT = SshEndpoint(address="203.0.113.10", port=22, user="agents-toolkit")


def machine(state: MachineConnectionState = MachineConnectionState.CONNECTED) -> Machine:
    problem = ServerProblem.UNREACHABLE if state == MachineConnectionState.UNREACHABLE else None
    return Machine(
        id=BOX,
        name="build box",
        endpoint=ENDPOINT,
        connection=MachineConnection(state=state, since=NOW, problem=problem),
    )


def server_session(detached: bool) -> ActiveSession:
    return dataclasses.replace(
        active_session(cwd=COPY), machine_id=BOX, launch="0123456789abcdef0123456789abcdef", detached=detached or None
    )


def mapping(**changes: object) -> FolderState:
    state = FolderState(machine_id=BOX, local_folder=LOCAL, server_folder=COPY, activity=FolderActivity.IN_STEP)
    return dataclasses.replace(state, **changes)


CONFLICT = FolderConflict(
    path="README.md",
    kind=FolderConflictKind.BOTH_CHANGED,
    local=FolderSide(kind=FolderEntryKind.FILE),
    server=FolderSide(kind=FolderEntryKind.FILE),
)


def test_a_server_s_tile_names_its_machine_after_the_plan_in_its_tooltip_and_its_launch_name() -> None:
    main = dataclasses.replace(accounts.initial(NOW).accounts[0], machine_id=BOX)

    row = card_rows.account(main, "Max 5x", None, False, EN, NOW, False, "build box")

    assert row.plan == "Max 5x · build box"
    assert row.plan_name == "Max 5x"
    assert row.launch_name == "Claude · Main · build box"
    assert "Runs on build box" in row.tooltip
    assert row.list_name == "Main (build box)"
    assert row.is_server


def test_this_computer_s_tile_is_as_before() -> None:
    row = card_rows.account(accounts.initial(NOW).accounts[0], "Pro", None, False, EN, NOW)

    assert row.plan == "Pro"
    assert row.list_name == "Main"
    assert "Runs on" not in row.tooltip
    assert not row.is_server


def test_a_detached_server_session_offers_attach_and_its_mapped_folder_and_names_its_machine_first() -> None:
    session = server_session(True)

    row = card_rows.session(session, EN, accounts.initial(NOW), mappings=(mapping(),), machine_name="build box")

    assert row.details.startswith("build box · ")
    assert "detached" in row.details
    assert row.show_attach
    assert not row.show_focus
    assert row.folder_to_open == LOCAL
    assert not row.has_conflicts
    assert not dataclasses.replace(row, attaching=True).show_attach


def test_a_folder_in_conflict_is_said_right_after_the_server_where_a_narrow_card_still_shows_it() -> None:
    session = server_session(True)
    folder = mapping(conflicts=(CONFLICT,))

    row = card_rows.session(session, EN, accounts.initial(NOW), mappings=(folder,), machine_name="build box")

    assert row.details.startswith("build box · files: conflicts · ")
    assert row.details.endswith("· detached")
    assert row.has_conflicts


def test_detached_stays_last_also_after_the_subscription_s_name_of_an_agent_with_several() -> None:
    local = accounts.initial(NOW)
    server_main = Account(
        id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=BOX
    )
    work = Account(id="work", name="Work", is_main=False, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=BOX)
    state = dataclasses.replace(local, accounts=(*local.accounts, server_main, work))
    session = dataclasses.replace(server_session(True), account_id="work")

    row = card_rows.session(session, EN, state, mappings=(mapping(),), machine_name="build box")

    assert row.details.endswith("· Work · detached")


def test_a_finished_server_session_names_its_server_and_resumes_through_the_local_folder_its_copy_is_of() -> None:
    box = Machine(id=BOX, name="build box")
    places = RecentPlaces((mapping(),), (box,))
    recent = RecentSession(
        session_id="11111111-2222-4333-8444-555555555555",
        title="Fix the build",
        cwd=COPY,
        last_activity=NOW - timedelta(hours=1),
        prompt_text="",
        agent=AgentKind.CLAUDE,
        machine_id=BOX,
    )
    here = dataclasses.replace(recent, machine_id=None, cwd="/home/user/Projects/site")

    row = card_rows.recent(recent, EN, NOW, places=places)
    unmapped = card_rows.recent(recent, EN, NOW, places=dataclasses.replace(NONE, machines=(box,)))
    local = card_rows.recent(here, EN, NOW, places=places)

    assert row.details.startswith("build box · api · ")
    assert row.resume_folder == LOCAL
    assert unmapped.resume_folder is None
    assert unmapped.details[len("build box · ") :].startswith("api-2 · ")
    assert local.resume_folder == "/home/user/Projects/site"
    assert local.details.startswith("site · ")


def test_an_attached_server_session_goes_to_its_terminal_and_without_a_mapping_has_no_folder() -> None:
    session = server_session(False)

    row = card_rows.session(session, EN, accounts.initial(NOW), machine_name="build box")

    assert row.show_focus
    assert not row.show_attach
    assert not row.can_open_folder


# The card's servers.


def server_card(
    state: MachineConnectionState = MachineConnectionState.CONNECTED,
) -> tuple[CardViewModel, FakeActions, FakeSettings, FakeState]:
    actions = FakeActions()
    settings = FakeSettings()
    view_model = CardViewModel(actions, EN, False, False, settings, True)
    view_model.machines = (machine(state),)
    local = accounts.initial(NOW)
    server_main = Account(
        id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=BOX
    )
    published = FakeState(
        accounts=dataclasses.replace(
            local, accounts=(*local.accounts, server_main), default_account_id="build-box/main"
        )
    )
    return view_model, actions, settings, published


def scan_with_server(**changes: object) -> SessionsSnapshot:
    base = snapshot()
    servers = (ServerScan(machine_id=BOX, read_at=NOW, installed=(AgentKind.CLAUDE,)),)
    return dataclasses.replace(base, servers=servers, **changes)


def test_an_unreachable_server_s_tile_is_faint_and_new_agent_waits_saying_why() -> None:
    view_model, actions, _, published = server_card(MachineConnectionState.UNREACHABLE)
    scan = scan_with_server()

    view_model.apply(scan, published)

    tile = next(item for item in view_model.accounts if item.row.key == "build-box/main")
    assert tile.opacity == pytest.approx(0.45)
    assert tile.show_machine_mark
    assert view_model.selected_tile is not None
    assert view_model.selected_tile.key == "build-box/main"
    assert not view_model.can_start_agent
    assert view_model.launch_note == "build box is not connected: unreachable"
    assert view_model.new_agent_tip == view_model.launch_note
    view_model.new_agent()
    assert not [call for call in actions.calls if call[0] == "new_agent_on"]


def test_a_connected_server_s_tile_starts_agents_and_names_its_machine() -> None:
    view_model, _, _, published = server_card()
    scan = scan_with_server()

    view_model.apply(scan, published)

    assert view_model.can_start_agent
    assert view_model.launch_note == ""
    assert view_model.launch_name == "Claude · Main · build box"


def test_new_agent_on_a_server_s_main_codex_that_is_not_signed_in_there_runs_its_sign_in_first() -> None:
    """A server's accounts carry every agent's main subscription, signed in or not; Codex's browser sign-in cannot reach
    the server, so New agent runs its device sign-in through ssh -t until the server's scan lists Codex as signed in."""
    codex = Account(id="codex", name="Main", is_main=True, created_at=NOW, agent=AgentKind.CODEX, machine_id=BOX)
    extra = dataclasses.replace(codex, id="work", name="Work", is_main=False)
    not_yet = dataclasses.replace(
        snapshot(), servers=(ServerScan(machine_id=BOX, read_at=NOW, installed=(AgentKind.CLAUDE, AgentKind.CODEX)),)
    )
    signed_in = dataclasses.replace(
        snapshot(),
        servers=(
            ServerScan(
                machine_id=BOX,
                read_at=NOW,
                installed=(AgentKind.CLAUDE, AgentKind.CODEX),
                signed_in=(AgentKind.CODEX,),
            ),
        ),
    )

    assert card_rows.signs_in_first(codex, not_yet)
    assert not card_rows.signs_in_first(codex, signed_in)
    assert not card_rows.signs_in_first(extra, not_yet)
    assert not card_rows.signs_in_first(dataclasses.replace(codex, machine_id=None), snapshot())
    claude = Account(id="main", name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=BOX)
    assert not card_rows.signs_in_first(claude, not_yet)

    view_model, _, _, published = server_card()
    with_codex = FakeState(
        accounts=dataclasses.replace(published.accounts, accounts=(*published.accounts.accounts, codex))
    )
    view_model.apply(not_yet, with_codex)
    tile = next(item.row for item in view_model.accounts if item.row.key == "build-box/codex")
    request = tile.new_agent_request(LOCAL)
    assert (request.sign_in, request.machine_id, request.agent) == (True, BOX, AgentKind.CODEX)

    view_model.apply(signed_in, with_codex)
    tile = next(item.row for item in view_model.accounts if item.row.key == "build-box/codex")
    assert not tile.new_agent_request(LOCAL).sign_in


def test_a_click_on_a_detached_row_attaches_and_the_row_looks_busy_until_it_is_attached() -> None:
    async def run() -> None:
        view_model, actions, _, published = server_card()
        session = server_session(True)
        scan = scan_with_server(sessions=(session,))
        view_model.apply(scan, published)
        row = view_model.sessions[0].row
        assert row.show_attach

        view_model.sessions[0].commands.focus(row)
        await asyncio.sleep(0)

        assert view_model.sessions[0].row.attaching
        view_model.apply(scan, published)
        assert view_model.sessions[0].row.attaching
        attached = scan_with_server(sessions=(server_session(False),))
        view_model.apply(attached, published)
        assert not view_model.sessions[0].row.attaching
        assert "focus" in actions.names()

    asyncio.run(run())


def test_a_launch_waiting_for_its_first_copy_shows_it_on_its_tile_and_the_launch_line_until_it_returns() -> None:
    view_model, _, _, published = server_card()
    scan = scan_with_server()
    view_model.apply(scan, published)
    request = LaunchRequest(folder=LOCAL, account_id="main", agent=AgentKind.CLAUDE, sign_in=False, machine_id=BOX)

    view_model.launch_waiting("client-1", request)
    view_model.folder_mappings = (
        mapping(activity=FolderActivity.FIRST_PASS, progress=FolderProgress(files=120, bytes=0, total_files=300)),
    )

    tile = next(item for item in view_model.accounts if item.row.key == "build-box/main")
    assert tile.progress == pytest.approx(40.0)
    assert view_model.launch_note == "Copying to build box: files: 120 of 300"
    assert view_model.is_launch_copying and not view_model.is_launch_copy_unmeasured
    assert view_model.launch_copy_fraction == pytest.approx(0.4)
    view_model.launch_settled("client-1", NOW)
    tile = next(item for item in view_model.accounts if item.row.key == "build-box/main")
    assert tile.progress is None
    assert view_model.launch_note == ""


def test_resolve_on_a_row_asks_for_its_folder_in_the_settings() -> None:
    view_model, _, settings, published = server_card()
    folder = mapping(conflicts=(CONFLICT,))
    view_model.folder_mappings = (folder,)
    scan = scan_with_server(sessions=(server_session(False),))
    view_model.apply(scan, published)
    asked: list[FolderState] = []
    view_model.folder_requested.connect(asked.append)

    row = view_model.sessions[0].row
    assert row.has_conflicts
    view_model.sessions[0].commands.resolve(row)

    assert asked == [folder]
    assert settings.folders == [folder]


def test_cancel_gives_up_every_launch_the_card_waits_on_and_drops_the_copy_s_bar() -> None:
    view_model, actions, _, published = server_card()
    view_model.apply(scan_with_server(), published)
    request = LaunchRequest(folder=LOCAL, account_id="main", agent=AgentKind.CLAUDE, sign_in=False, machine_id=BOX)
    view_model.launch_started("client-1", NOW)
    view_model.launch_waiting("client-1", request)
    view_model.folder_mappings = (mapping(activity=FolderActivity.FIRST_PASS, progress=None),)
    assert view_model.is_launching and view_model.is_launch_copying and view_model.is_launch_copy_unmeasured

    view_model.cancel_launches()

    assert not view_model.is_launching
    assert not view_model.is_launch_copying
    assert ("cancel_launches", (("client-1",),)) in actions.calls
    tile = next(item for item in view_model.accounts if item.row.key == "build-box/main")
    assert tile.progress is None
