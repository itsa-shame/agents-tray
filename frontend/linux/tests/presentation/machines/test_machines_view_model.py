"""Settings › Machines (the Windows client's MachinesViewModelTests.cs): the table, the selected server's details and
links, the rename checked first, the update inline, a server's folders."""

from __future__ import annotations

import asyncio

from agents_toolkit.presentation.machines.machines_view_model import MachinesViewModel
from agents_toolkit.presentation.machines.update_sheet import UpdateSheet
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    LOCAL_MACHINE_ID,
    FolderActivity,
    FolderState,
    Language,
    Machine,
    MachineConnection,
    MachineConnectionState,
    MachineRunOutcome,
    ServerProblem,
    SshEndpoint,
)
from presentation.machines.fakes import NOW, FakeFoldersActions, FakeMachineActions, turn

EN = texts_for(Language.EN)
KEY = "/home/user/.ssh/id_ed25519"
BUILD = Machine(
    id="build-box",
    name="build box",
    endpoint=SshEndpoint(address="203.0.113.10", port=22, user="agents-toolkit", identity_file=KEY),
    known_build="0.10.0+abc1234",
    connection=MachineConnection(state=MachineConnectionState.CONNECTED, since=NOW),
)
LAB = Machine(
    id="lab",
    name="lab",
    endpoint=SshEndpoint(address="198.51.100.7", port=2222, user="agents-toolkit"),
    connection=MachineConnection(
        state=MachineConnectionState.UNREACHABLE, since=NOW, problem=ServerProblem.UNREACHABLE
    ),
)
LOCAL = Machine(id=LOCAL_MACHINE_ID, name="workstation")


class Pages:
    def __init__(self) -> None:
        self.shown: list[tuple[SettingsPageId, str | None]] = []

    def show(self, page: SettingsPageId, machine: str | None) -> None:
        self.shown.append((page, machine))


def page(actions: FakeMachineActions, pages: Pages | None = None) -> MachinesViewModel:
    model = MachinesViewModel(actions, FakeFoldersActions(), EN, (pages or Pages()).show)
    model.show_machines((LOCAL, BUILD, LAB))
    return model


def mapping(machine: str, local: str, server: str, activity: FolderActivity) -> FolderState:
    return FolderState(machine_id=machine, local_folder=local, server_folder=server, activity=activity)


def test_the_table_lists_this_computer_first_then_each_server_with_address_and_state() -> None:
    model = page(FakeMachineActions())

    assert [row.name for row in model.rows] == ["This computer (workstation)", "build box", "lab"]
    assert [row.address for row in model.rows] == [
        "",
        "agents-toolkit@203.0.113.10",
        "agents-toolkit@198.51.100.7:2222",
    ]
    assert [row.state for row in model.rows] == ["—", "connected", "unreachable"]
    assert [row.level for row in model.rows] == [StateLevel.NORMAL, StateLevel.NORMAL, StateLevel.CRITICAL]
    assert [row.row_id for row in model.rows] == ["machine:local", "machine:build-box", "machine:lab"]
    assert model.is_local_selected
    assert not model.can_remove


def test_a_selected_server_shows_its_link_address_key_and_build_and_links_to_its_pages() -> None:
    pages = Pages()
    model = page(FakeMachineActions(), pages)
    model.select("build-box")

    assert model.connection_text == "connected"
    assert not model.has_problem
    assert model.key_text == KEY
    assert model.build_text == "0.10.0+abc1234"
    assert model.can_update
    model.show_subscriptions()
    model.show_installs()
    assert pages.shown == [(SettingsPageId.SUBSCRIPTIONS, "build-box"), (SettingsPageId.VERSIONS, "build-box")]

    model.select("lab")
    assert model.has_problem
    assert not model.can_update
    assert model.can_clean
    assert model.key_text == EN.machine_key_agent


def test_a_rename_checks_the_name_before_it_asks_and_shows_the_backend_s_refusal() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        model = page(actions)
        model.select("build-box")
        model.rename()
        editor = next(row.editor for row in model.rows if row.is_editing)
        assert editor is not None

        editor.name = "two\nlines"
        editor.save()
        assert editor.error == EN.machine_name_invalid
        assert actions.renamed == []

        actions.rename_error = "refused"
        editor.name = "builder"
        editor.save()
        assert editor.error == "refused"

        actions.rename_error = None
        editor.save()
        assert not any(row.is_editing for row in model.rows)
        assert actions.renamed[-1] == ("build-box", "builder")

    asyncio.run(scenario())


def test_update_opens_its_sheet_which_runs_it_and_says_when_it_is_done() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        actions.run = asyncio.get_running_loop().create_future()
        model = page(actions)
        opened: list[SheetViewModel] = []
        model.open_sheet = opened.append
        model.select("build-box")
        assert model.can_open_update

        model.open_update()
        sheet = opened[0]
        assert isinstance(sheet, UpdateSheet) and sheet.card_id == "update-sheet"
        assert sheet.primary_id == "machine-update-run" and sheet.primary_text == model.t.update_machine
        sheet.primary()
        await turn()
        assert model.shows_update and sheet.primary_text is None and sheet.close_text == model.t.close
        assert not model.can_update
        assert not model.can_remove
        # Closed while it runs: the run goes on, and Update… opens on it again.
        sheet.close()
        assert model.can_open_update

        actions.run.set_result(MachineRunOutcome(machine=BUILD, kept_packages=()))
        await turn()
        assert model.update_done_text == "build box is updated."
        assert model.has_update_done
        model.select("lab")
        assert not model.shows_update

    asyncio.run(scenario())


def test_the_folders_of_the_selected_server_list_with_their_state_and_a_card_opens_one() -> None:
    model = page(FakeMachineActions())
    model.show_folders(
        (
            mapping(
                "build-box", "/home/user/Projects/site", "/home/agents-toolkit/projects/site-1", FolderActivity.IN_STEP
            ),
            mapping(
                "build-box", "/home/user/Projects/api", "/home/agents-toolkit/projects/api-2", FolderActivity.PAUSED
            ),
            mapping("lab", "/home/user/Projects/docs", "/home/agents-toolkit/projects/docs-3", FolderActivity.IN_STEP),
        )
    )

    model.show_folder("build-box", "/home/user/Projects/api")
    assert model.can_update
    assert model.can_map_folder

    assert [row.local_folder for row in model.folder_rows] == ["/home/user/Projects/site", "/home/user/Projects/api"]
    assert [row.state for row in model.folder_rows] == ["in step", "paused: the server is unreachable"]
    assert model.folder_rows[1].is_selected
    assert model.folder_rows[1].row_id == "folder:/home/user/Projects/api"
    folder = model.folder_details.folder
    assert folder is not None
    assert folder.local_folder == "/home/user/Projects/api"
    model.select("lab")
    assert [row.local_folder for row in model.folder_rows] == ["/home/user/Projects/docs"]


def test_add_remove_clean_and_the_folders_plus_go_to_the_shell() -> None:
    async def scenario() -> None:
        actions = FakeMachineActions()
        folders = FakeFoldersActions()
        model = MachinesViewModel(actions, folders, EN, Pages().show)
        model.show_machines((LOCAL, BUILD, LAB))

        model.add()
        model.remove()
        model.add_folder()
        assert (actions.opened_add, actions.removed, folders.mapped) == (1, [], [])

        model.select("build-box")
        model.remove()
        model.clean()
        model.add_folder()
        await turn()
        assert actions.removed == [BUILD]
        assert actions.opened_clean == [BUILD]
        assert folders.mapped == ["build-box"]
        assert model.cancel_editing() is False

    asyncio.run(scenario())
