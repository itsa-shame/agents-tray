"""The card with a server's subscriptions and sessions in the backend's answers (protocol 4): tiles, looks, usage,
plans, defaults, selection and configurations by machine and id, so two machines' `main` never mix
(UI/Components/Card/ViewModels/CardViewModel.cs as the WinUI client keys it)."""

from __future__ import annotations

import dataclasses
from types import MappingProxyType

from agents_toolkit.domain import accounts, sessions
from agents_toolkit.presentation.card import card_rows
from agents_toolkit.presentation.card.view_model import CardViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    Account,
    AccountsState,
    AccountUsage,
    AgentKind,
    AgentLaunchConfigs,
    FolderActivity,
    FolderPreparation,
    FolderState,
    Language,
    LaunchConfig,
    ServerScan,
    ServerSettings,
    SessionsSnapshot,
    TileColor,
    TileLook,
)
from presentation.card.fakes import NOW, FakeActions, FakeSettings, FakeState, active_session, snapshot

EN = texts_for(Language.EN)
SERVER = "build-server"


def merged(default_key: str = accounts.MAIN_ID) -> AccountsState:
    local = accounts.initial(NOW)
    server = (
        Account(
            id=accounts.MAIN_ID, name="Main", is_main=True, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=SERVER
        ),
        Account(id="codex", name="Main", is_main=True, created_at=NOW, agent=AgentKind.CODEX, machine_id=SERVER),
    )
    return dataclasses.replace(local, accounts=(*local.accounts, *server), default_account_id=default_key)


def usage(account_id: str, machine_id: str | None, plan: str | None = None) -> AccountUsage:
    return dataclasses.replace(
        sessions.usage_of(account_id, None, None, NOW), plan=plan, machine_id=machine_id
    )  # fmt: skip


def scan(*, with_server: bool = True) -> SessionsSnapshot:
    base = snapshot(
        usage={"main": usage("main", None), "build-server/main": usage("main", SERVER), "build-server/codex": usage(
            "codex", SERVER, "Plus")},
    )  # fmt: skip
    servers = (
        (ServerScan(machine_id=SERVER, read_at=NOW, installed=(AgentKind.CLAUDE, AgentKind.CODEX), main_plan="Pro"),)
        if with_server
        else ()
    )
    return dataclasses.replace(base, servers=servers)


def card() -> tuple[CardViewModel, FakeActions, FakeSettings]:
    actions = FakeActions()
    settings = FakeSettings()
    return CardViewModel(actions, EN, False, False, settings, True), actions, settings


def published(**changes: object) -> FakeState:
    return dataclasses.replace(FakeState(accounts=merged()), **changes)


def test_a_server_s_tiles_follow_this_computer_s_with_its_own_plan_and_agents() -> None:
    view_model, _, settings = card()

    view_model.apply(scan(), published())

    rows = [item.row for item in view_model.accounts]
    assert [row.key for row in rows] == ["main", "build-server/main", "build-server/codex"]
    assert [row.plan for row in rows] == ["Max 5x", "Pro", "Plus"]
    # The settings get every machine's subscriptions; each page takes the ones it lists (R7).
    assert [tile.key for tile in settings.tiles] == ["main", "build-server/main", "build-server/codex"]


def test_a_server_not_in_the_scan_shows_no_tiles() -> None:
    view_model, _, _ = card()

    view_model.apply(scan(with_server=False), published())

    assert [item.row.key for item in view_model.accounts] == ["main"]


def test_two_mains_have_their_own_look_selection_and_default() -> None:
    view_model, actions, _ = card()
    looks = {"build-server/main": TileLook(hidden=False, color=TileColor.TEAL)}
    state = published(config=dataclasses.replace(FakeState().config, tiles=looks), accounts=merged("build-server/main"))

    view_model.apply(scan(), state)
    view_model.accounts[0].commands.select_account("build-server/main")
    view_model.apply(scan(), state)
    view_model.hide_tile("build-server/main")

    tints = {item.row.key: item.tint for item in view_model.accounts}
    assert tints == {"main": TileColor.NONE, "build-server/main": TileColor.TEAL, "build-server/codex": TileColor.NONE}
    defaults = [item.row.key for item in view_model.accounts if item.row.is_default]
    assert defaults == ["build-server/main"]
    selected = view_model.selected_tile
    assert selected is not None
    assert selected.machine_id == SERVER
    assert actions.calls[-1] == ("set_tile_look", (SERVER, "main", TileLook(hidden=True, color=TileColor.TEAL)))
    assert view_model.tile_of("main") is not None
    assert view_model.tile_of("build-server/main") is not None


def test_a_hidden_server_tile_leaves_this_computer_s_main_on_the_card() -> None:
    view_model, _, _ = card()
    looks = {"build-server/main": TileLook(hidden=True, color=TileColor.NONE)}

    view_model.apply(scan(), published(config=dataclasses.replace(FakeState().config, tiles=looks)))

    assert [item.row.key for item in view_model.accounts] == ["main", "build-server/codex"]
    assert view_model.hidden_tile_count == 1


def test_a_server_s_tile_names_the_server_s_configuration() -> None:
    view_model, _, _ = card()
    fast = LaunchConfig(id="fast", name="Fast", arguments=(), environment=())
    configs = AgentLaunchConfigs(
        items=(fast,), default_id=None, subscriptions=MappingProxyType({"codex": "fast"}), machine_id=SERVER
    )
    servers = (ServerSettings(machine_id=SERVER, launch_configs={AgentKind.CODEX: configs}, versions={}),)

    view_model.apply(scan(), published(servers=servers))

    server_codex = view_model.tile_of("build-server/codex")
    assert server_codex is not None
    assert server_codex.config_name == "Fast"


def test_a_server_s_session_names_the_server_s_subscription() -> None:
    state = merged()
    work = Account(id="work", name="Work", is_main=False, created_at=NOW, agent=AgentKind.CLAUDE, machine_id=SERVER)
    state = dataclasses.replace(state, accounts=(*state.accounts, work))
    remote = dataclasses.replace(active_session(account_id="work"), machine_id=SERVER)
    local = active_session(account_id="work")

    assert "Work" in card_rows.session(remote, EN, state, False, NOW).details
    assert "Work" not in card_rows.session(local, EN, state, False, NOW).details
    assert not card_rows.session(remote, EN, state, False, NOW).is_local


def test_the_folder_mappings_the_controller_sets_show_on_the_next_apply() -> None:
    view_model, _, _ = card()
    copy = "/home/agents-toolkit/projects/site-0a1b2c3d"
    remote = dataclasses.replace(active_session(cwd=copy), machine_id=SERVER)
    preparing = FolderState(
        machine_id=SERVER,
        local_folder="/home/user/projects/site",
        server_folder=copy,
        activity=FolderActivity.PREPARING,
        preparing=FolderPreparation.CONNECTING,
    )
    view_model.apply(dataclasses.replace(scan(), sessions=(remote,)), published())
    before = view_model.sessions[0].row.details

    view_model.folder_mappings = (preparing,)
    view_model.apply(dataclasses.replace(scan(), sessions=(remote,)), published())

    assert EN.files_preparing not in before
    assert view_model.folder_mappings == (preparing,)
    # The mark comes right after the server's name (U19; no machines told here: the id stands for the name).
    assert before.startswith(SERVER + " · ")
    assert view_model.sessions[0].row.details == before.replace(SERVER + " · ", SERVER + " · files: preparing · ", 1)
