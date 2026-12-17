"""The shared memory and the copy between agents (docs/shared-memory/PLAN.md): their samples, calls and notification,
and the fields the subscriptions, the settings and a machine got."""

from __future__ import annotations

import asyncio
import json
from pathlib import Path
from typing import Any, cast

from agents_tray.protocol import _wire, api
from agents_tray.protocol._wire import from_json, list_of, obj, to_json
from agents_tray.protocol.backend import RemoteBackend
from agents_tray.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_tray.protocol.models import (
    Account,
    AgentKind,
    AppConfig,
    Machine,
    MachineMemory,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    MemoryProblem,
    MemoryState,
    SyncChangeKind,
    TransferKind,
    TransferNoteKind,
    TransferReport,
)
from support.fake_backend import FakeBackend, Handler, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)


def _sample[T](codec: _wire.Codec[T], name: str) -> T:
    return from_json(codec, FIXTURES[name]["value"])


def _options() -> BackendClientOptions:
    return BackendClientOptions(
        instance_dir=Path("/home/user/.local/share/AgentsTray/backend"),
        client_name="agents-tray",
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


def test_a_transfer_s_report_keeps_its_changes_and_notes() -> None:
    report = _sample(obj(TransferReport), "transfer")

    assert [(change.kind, change.name, change.change, change.skipped) for change in report.changes] == [
        (TransferKind.SKILLS, "review", SyncChangeKind.REPLACED, False),
        (TransferKind.RULES, "api", SyncChangeKind.ADDED, False),
        (TransferKind.SKILLS, "review", SyncChangeKind.ADDED, True),
        (TransferKind.SERVERS, "feed", SyncChangeKind.ADDED, True),
        (TransferKind.INSTRUCTIONS, "", SyncChangeKind.ADDED, False),
    ]
    assert report.changes[0].notes[0].kind is TransferNoteKind.AGENT_ONLY_FIELDS
    assert report.changes[0].notes[0].detail == "allowed-tools, context"
    assert report.changes[3].notes[0].detail is None
    assert report.backup_folder is not None and report.backup_folder.endswith("antigravity-work")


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
                "subscriptions.transferPreview": _returns(FIXTURES["transfer"]["value"]),
                "subscriptions.transfer": _returns(FIXTURES["transfer"]["value"]),
                "subscriptions.addWithFolder": _returns(change),
            }
        )
        remote = await _connect(backend)
        kinds = (TransferKind.SKILLS, TransferKind.RULES)

        info = await remote.memory.info()
        enabled = await remote.memory.set_enabled(True)
        groups = await remote.memory.import_preview()
        feedback = MemoryImportChoice(agent=AgentKind.CLAUDE, project="acme-site", type="feedback")
        imported = await remote.memory.import_notes((feedback,))
        await remote.subscriptions.set_shared_memory(None, "work", False)
        await remote.subscriptions.transfer_preview(None, None, AgentKind.CODEX, ("main", "work"), kinds)
        await remote.subscriptions.transfer_preview("build-server", "codex", AgentKind.CODEX, ("main",), kinds)
        copied = await remote.subscriptions.transfer(None, "codex", ("main",), kinds)
        await remote.subscriptions.add_with_folder(None, AgentKind.CODEX, "Work", (), ("main",), False)
        await remote.subscriptions.add_with_folder(None, AgentKind.CODEX, "Work", ())

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        assert sent == [
            ("memory.info", None),
            ("memory.setEnabled", {"enabled": True}),
            ("memory.importPreview", None),
            ("memory.import", {"choices": [{"agent": "claude", "project": "acme-site", "type": "feedback"}]}),
            ("subscriptions.setSharedMemory", {"id": "work", "connected": False}),
            (
                "subscriptions.transferPreview",
                {"agent": "codex", "sources": ["main", "work"], "kinds": ["skills", "rules"]},
            ),
            (
                "subscriptions.transferPreview",
                {
                    "machineId": "build-server",
                    "id": "codex",
                    "agent": "codex",
                    "sources": ["main"],
                    "kinds": ["skills", "rules"],
                },
            ),
            ("subscriptions.transfer", {"id": "codex", "sources": ["main"], "kinds": ["skills", "rules"]}),
            (
                "subscriptions.addWithFolder",
                {"agent": "codex", "name": "Work", "items": [], "sources": ["main"], "sharedMemory": False},
            ),
            ("subscriptions.addWithFolder", {"agent": "codex", "name": "Work", "items": [], "sharedMemory": True}),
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
        assert len(copied.changes) == 5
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
