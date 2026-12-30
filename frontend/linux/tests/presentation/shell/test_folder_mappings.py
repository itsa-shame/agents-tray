"""The client's folder mappings: folders.list once connected and after a reconnect, replaced whole by each
folders.changed; a change that comes while a list is on its way wins."""

from __future__ import annotations

import asyncio

from agents_toolkit.presentation.shell.folder_mappings import FolderMappings
from agents_toolkit.protocol import api
from agents_toolkit.protocol.models import FolderActivity, FoldersChange, FolderState
from agents_toolkit.protocol.rpc import BackendErrorCode
from presentation.shell.fakes import ScriptedBackend, raises, returns, settle

SERVER = "build-server"
SITE = FolderState(
    machine_id=SERVER,
    local_folder="/home/user/Projects/site",
    server_folder="/home/agents-toolkit/projects/site-0a1b2c3d",
    activity=FolderActivity.FIRST_PASS,
)
NOTES = FolderState(
    machine_id=SERVER,
    local_folder="/home/user/notes",
    server_folder="/home/agents-toolkit/projects/notes-12345678",
    activity=FolderActivity.IN_STEP,
)


def mirror(listed: tuple[FolderState, ...] = (SITE, NOTES)) -> tuple[FolderMappings, ScriptedBackend, list[None]]:
    backend = ScriptedBackend()
    backend.answers[api.FOLDERS_LIST] = returns(listed)
    mappings = FolderMappings(backend)
    fired: list[None] = []
    mappings.changed.connect(lambda: fired.append(None))
    return mappings, backend, fired


def test_the_mappings_are_listed_once_and_then_replaced_whole_by_each_change() -> None:
    async def scenario() -> None:
        mappings, backend, fired = mirror()
        assert mappings.folders == ()

        await mappings.load()
        assert mappings.folders == (SITE, NOTES)

        backend.folders_changed.emit(FoldersChange(folders=(NOTES,)))
        assert mappings.folders == (NOTES,)
        assert backend.methods() == [api.FOLDERS_LIST]
        assert len(fired) == 2

    asyncio.run(scenario())


def test_a_change_that_brings_nothing_new_is_not_told() -> None:
    async def scenario() -> None:
        mappings, backend, fired = mirror()
        await mappings.load()

        backend.folders_changed.emit(FoldersChange(folders=(SITE, NOTES)))
        await mappings.load()

        assert len(fired) == 1

    asyncio.run(scenario())


def test_a_change_during_the_list_is_newer_than_its_answer() -> None:
    async def scenario() -> None:
        mappings, backend, _ = mirror()

        listing = asyncio.ensure_future(mappings.load())
        await asyncio.sleep(0)  # the list is on its way
        backend.folders_changed.emit(FoldersChange(folders=(NOTES,)))
        await listing

        assert backend.methods() == [api.FOLDERS_LIST]
        assert mappings.folders == (NOTES,)

    asyncio.run(scenario())


def test_the_mappings_are_listed_again_after_a_reconnect() -> None:
    async def scenario() -> None:
        mappings, backend, _ = mirror()
        await mappings.load()
        backend.answers[api.FOLDERS_LIST] = returns((NOTES,))

        backend.reconnected.emit()
        await settle()

        assert backend.methods() == [api.FOLDERS_LIST, api.FOLDERS_LIST]
        assert mappings.folders == (NOTES,)

    asyncio.run(scenario())


def test_a_list_that_fails_keeps_the_last_mappings() -> None:
    async def scenario() -> None:
        mappings, backend, fired = mirror()
        mappings.reload()
        await settle()
        backend.answers[api.FOLDERS_LIST] = raises("unknown method", BackendErrorCode.UNSUPPORTED)

        mappings.reload()
        await settle()

        assert mappings.folders == (SITE, NOTES)
        assert len(fired) == 1

    asyncio.run(scenario())
