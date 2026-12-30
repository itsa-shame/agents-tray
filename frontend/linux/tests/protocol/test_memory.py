"""The shared memory (docs/shared-memory/PLAN.md): its samples, calls and notification,
and the fields the subscriptions, the settings and a machine got."""

from __future__ import annotations

import asyncio
import json
from collections.abc import Mapping
from pathlib import Path
from typing import Any, cast

from agents_toolkit.protocol import _wire, api
from agents_toolkit.protocol._wire import from_json, list_of, obj, to_json
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import (
    Account,
    AgentKind,
    AppConfig,
    Machine,
    MachineMemory,
    MemoryDiffLine,
    MemoryDiffLineKind,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    MemoryPageInfo,
    MemoryPageText,
    MemoryProblem,
    MemorySaveOutcome,
    MemoryState,
    MemoryWriter,
    MemoryWriterKind,
)
from support.fake_backend import FakeBackend, Handler, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)


def _sample[T](codec: _wire.Codec[T], name: str) -> T:
    return from_json(codec, FIXTURES[name]["value"])


def _options() -> BackendClientOptions:
    return BackendClientOptions(
        instance_dir=Path("/home/user/.local/share/AgentsToolkit/backend"),
        client_name="agents-toolkit",
        executable=None,
        arguments=(),
        start_timeout=2.0,
        build="b1",
    )


async def _connect(backend: FakeBackend) -> RemoteBackend:
    async def open_channel(_: Path) -> Channel | None:
        return backend.channel

    return await RemoteBackend.connect(_options(), BackendConnector(_options(), open_channel, lambda _e, _a: None))


def _returns(value: object) -> Handler:
    return lambda _: value


def test_the_store_s_facts_read_into_typed_values_and_leave_out_what_they_lack() -> None:
    downloading, running, failed = _sample(list_of(obj(MemoryInfo)), "memory")

    assert (downloading.state, downloading.downloaded_bytes, downloading.download_bytes) == (
        MemoryState.DOWNLOADING,
        12_582_912,
        30_041_099,
    )
    assert (running.state, running.installed, running.url, running.data_bytes) == (
        MemoryState.RUNNING,
        True,
        "http://127.0.0.1:49374",
        1_048_576,
    )
    assert (failed.state, failed.problem) == (MemoryState.FAILED, MemoryProblem.HASH_MISMATCH)
    assert "url" not in cast(dict[str, object], to_json(obj(MemoryInfo), failed))
    # A store that was never enabled: only its version is told.
    assert from_json(obj(MemoryInfo), {"version": "3.7.5"}) == MemoryInfo(version="3.7.5")


def test_a_server_s_memory_and_the_new_fields_read_with_their_defaults() -> None:
    linked = _sample(obj(MachineMemory), "machine_memory")
    server = {"id": "build-server", "name": "Build server", "memory": FIXTURES["machine_memory"]["value"]}

    assert linked == MachineMemory(
        version="3.7.5", connected=True, reachable=True, archive="ai-memory-linux-x86_64.tar.gz"
    )
    assert from_json(obj(Machine), server).memory == linked
    assert from_json(obj(Machine), {"id": "local", "name": "workstation"}).memory is None
    assert to_json(obj(MachineMemory), MachineMemory()) == {"connected": False, "reachable": False}
    # A backend of before the shared memory leaves both out: connected by default, the store off.
    account: dict[str, object] = FIXTURES["accounts"]["value"]["accounts"][0]
    old = {key: value for key, value in account.items() if key != "sharedMemory"}
    assert from_json(obj(Account), old).shared_memory is True
    assert from_json(obj(Account), {**old, "sharedMemory": False}).shared_memory is False
    assert _sample(obj(AppConfig), "config").shared_memory is False


def test_each_call_sends_its_method_and_named_params() -> None:
    async def run() -> None:
        memory = FIXTURES["memory"]["value"]
        change = {"error": "notFound"}
        backend = FakeBackend(
            {
                api.HELLO: hello_answer(welcome()),
                "memory.info": _returns(memory[1]),
                "memory.setEnabled": _returns(memory[0]),
                "memory.importPreview": _returns(FIXTURES["memory_import_groups"]["value"]),
                "memory.import": _returns(FIXTURES["memory_import_result"]["value"]),
                "subscriptions.setSharedMemory": _returns(change),
                "subscriptions.addWithFolder": _returns(change),
            }
        )
        remote = await _connect(backend)

        info = await remote.memory.info()
        enabled = await remote.memory.set_enabled(True)
        groups = await remote.memory.import_preview()
        feedback = MemoryImportChoice(agent=AgentKind.CLAUDE, project="acme-site", type="feedback")
        imported = await remote.memory.import_notes((feedback,))
        await remote.subscriptions.set_shared_memory(None, "work", False)
        await remote.subscriptions.add_with_folder(None, AgentKind.CODEX, "Work", (), False, False)
        await remote.subscriptions.add_with_folder(None, AgentKind.CODEX, "Work", ())

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        assert sent == [
            ("memory.info", None),
            ("memory.setEnabled", {"enabled": True}),
            ("memory.importPreview", None),
            ("memory.import", {"choices": [{"agent": "claude", "project": "acme-site", "type": "feedback"}]}),
            ("subscriptions.setSharedMemory", {"id": "work", "connected": False}),
            (
                "subscriptions.addWithFolder",
                {"agent": "codex", "name": "Work", "items": [], "sharedMemory": False, "sharedToolkit": False},
            ),
            (
                "subscriptions.addWithFolder",
                {"agent": "codex", "name": "Work", "items": [], "sharedMemory": True, "sharedToolkit": True},
            ),
        ]
        assert info.state is MemoryState.RUNNING and enabled.state is MemoryState.DOWNLOADING
        assert groups == (
            MemoryImportGroup(agent=AgentKind.CLAUDE, project="acme-site", type="feedback", notes=3, new=2),
            MemoryImportGroup(agent=AgentKind.CLAUDE, project="acme-site", type="project", notes=5, new=0),
            MemoryImportGroup(agent=AgentKind.CODEX, project="_global", type="handbook", notes=1, new=1),
        )
        assert imported == MemoryImportResult(
            written=2, unchanged=3, failed=1, error="page body exceeds the size limit"
        )
        await remote.close()

    asyncio.run(run())


def test_a_change_of_the_store_reaches_its_event() -> None:
    async def run() -> None:
        backend = FakeBackend({api.HELLO: hello_answer(welcome())})
        remote = await _connect(backend)
        changes: list[MemoryInfo] = []
        remote.memory_changed.connect(changes.append)

        backend.send({"method": "memory.changed", "params": FIXTURES["memory"]["value"][0]})
        backend.send({"method": "memory.changed", "params": {"version": "3.7.5", "state": "dreaming"}})
        await asyncio.sleep(0.05)

        assert [change.state for change in changes] == [MemoryState.DOWNLOADING]  # the unknown state: logged
        await remote.close()

    asyncio.run(run())


def test_the_memory_browsers_pages_read_as_the_backend_sends_them() -> None:
    page = {
        "workspace": "default",
        "project": "acme-site",
        "path": "facts/ports.md",
        "title": "Ports",
        "kind": "fact",
        "added": "2026-12-20T10:00:00+00:00",
        "addedBy": {"kind": "import", "agent": "codex"},
        "changed": "2026-12-21T09:30:00+00:00",
        "changedBy": {"kind": "agent", "machineId": "build"},
        "versions": 2,
        "snippet": "listens on 8080",
    }
    (info,) = from_json(list_of(obj(MemoryPageInfo)), [page])

    assert info.added_by == MemoryWriter(kind=MemoryWriterKind.IMPORT, agent=AgentKind.CODEX)
    assert info.changed_by == MemoryWriter(kind=MemoryWriterKind.AGENT, machine_id="build")
    assert (info.versions, info.snippet, info.changed.hour) == (2, "listens on 8080", 9)

    version = {"id": "v1", "time": "2026-12-20T10:00:00+00:00", "writer": {"kind": "user"}, "characters": 4}
    text = from_json(obj(MemoryPageText), {"body": "8080", "versions": [version], "versionId": "v1", "canEdit": True})
    assert text.can_edit and text.version_id == "v1" and text.versions[0].writer.kind is MemoryWriterKind.USER
    assert from_json(obj(MemoryDiffLine), {"kind": "gap", "text": ""}).kind is MemoryDiffLineKind.GAP


def test_the_memory_browsers_calls_name_the_page_and_the_version() -> None:
    sent: list[tuple[str, object]] = []

    async def call(method: str, params: Mapping[str, object] | None, result: _wire.Codec[Any]) -> Any:
        sent.append((method, params))
        return from_json(result, "conflict" if method == api.MEMORY_SAVE_PAGE else [])

    async def scenario() -> None:
        memory = api.MemoryApi(call)
        assert await memory.pages("ports") == ()
        assert await memory.page_diff("default", "acme-site", "facts/ports.md", "v1") == ()
        saved = await memory.save_page("default", "acme-site", "facts/ports.md", "v1", "8080")
        assert saved is MemorySaveOutcome.CONFLICT

    asyncio.run(scenario())
    place = {"workspace": "default", "project": "acme-site", "path": "facts/ports.md", "versionId": "v1"}
    assert sent == [
        ("memory.pages", {"query": "ports"}),
        ("memory.pageDiff", place),
        ("memory.savePage", {**place, "body": "8080"}),
    ]
