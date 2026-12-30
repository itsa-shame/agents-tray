"""The shared toolkit (docs/shared-toolkit/PLAN.md): its samples, calls and notification, and the flags the
subscriptions and the settings got."""

from __future__ import annotations

import asyncio
import json
from pathlib import Path
from typing import Any

from agents_toolkit.protocol import _wire, api
from agents_toolkit.protocol._wire import from_json, list_of, obj
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import (
    Account,
    AgentKind,
    AppConfig,
    NotHereReason,
    ToolkitChangeKind,
    ToolkitDiffLineKind,
    ToolkitHistoryCause,
    ToolkitInfo,
    ToolkitKind,
    ToolkitMergeResult,
    ToolkitNoteKind,
    ToolkitPreviewInfo,
    ToolkitTextKind,
    ToolkitVariantKind,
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


def test_the_toolkit_s_facts_read_with_their_kinds_and_leave_out_what_they_lack() -> None:
    full, empty = _sample(list_of(obj(ToolkitInfo)), "toolkit")

    assert full.enabled
    assert [(count.kind, count.count) for count in full.counts] == [
        (ToolkitKind.SKILLS, 4),
        (ToolkitKind.RULES, 2),
        (ToolkitKind.AGENTS, 1),
        (ToolkitKind.SERVERS, 3),
    ]
    assert [(folder.folder, folder.machine_id, folder.failed, folder.unread) for folder in full.folders] == [
        ("local/main", None, 0, None),
        ("local/codex", None, 1, None),
        ("build-box/main", "build-box", 0, "the server is not connected"),
    ]
    review, lost = full.conflicts
    assert (review.kind, review.name, review.removed_in) == (ToolkitKind.SKILLS, "review", None)
    assert [variant.kind for variant in review.variants] == [ToolkitVariantKind.VALUE, ToolkitVariantKind.REMOVED]
    assert review.variants[0].text is not None and review.variants[0].text.endswith("Read the diff.")
    assert (lost.removed_in, lost.keys) == ("local/codex", ("skills/a", "skills/b", "rules/c"))
    assert full.foreign == ("lab",)
    assert full.last_pass is not None
    assert empty == ToolkitInfo()


def test_a_preview_and_a_merge_keep_their_changes_and_conflicts() -> None:
    preview = _sample(obj(ToolkitPreviewInfo), "toolkit_preview")
    refused, done = _sample(list_of(obj(ToolkitMergeResult)), "toolkit_merge")

    changes = preview.changes[0].changes
    assert [(change.kind, change.name, change.change, change.not_here) for change in changes] == [
        (ToolkitKind.SKILLS, "notes", ToolkitChangeKind.ADDED, None),
        (ToolkitKind.SERVERS, "files", ToolkitChangeKind.REPLACED, NotHereReason.OTHER_OS),
        (ToolkitKind.RULES, "sql", ToolkitChangeKind.REMOVED, None),
    ]
    notes = [note.kind for note in changes[0].notes]
    assert notes == [ToolkitNoteKind.AGENT_ONLY_FIELDS, ToolkitNoteKind.SHELL_INJECTION]
    assert changes[0].notes[0].detail == "allowed-tools"
    assert preview.unread[0].unread == "the server is not connected"
    assert not refused.done and refused.info is None and len(refused.conflicts) == 1
    assert done.done and done.info is not None and done.info.enabled


def test_the_subscriptions_and_the_settings_have_the_toolkit_s_flag() -> None:
    account: dict[str, object] = FIXTURES["accounts"]["value"]["accounts"][0]
    old = {key: value for key, value in account.items() if key != "sharedToolkit"}
    assert from_json(obj(Account), old).shared_toolkit is True
    assert from_json(obj(Account), {**old, "sharedToolkit": False}).shared_toolkit is False
    assert _sample(obj(AppConfig), "config").shared_toolkit is False


def test_each_call_sends_its_method_and_named_params() -> None:
    async def run() -> None:
        full = FIXTURES["toolkit"]["value"][0]
        change = {"error": "notFound"}
        backend = FakeBackend(
            {
                api.HELLO: hello_answer(welcome()),
                "toolkit.info": _returns(full),
                "toolkit.mergePreview": _returns(FIXTURES["toolkit_preview"]["value"]),
                "toolkit.enable": _returns(FIXTURES["toolkit_merge"]["value"][1]),
                "toolkit.disable": _returns({"enabled": False}),
                "toolkit.resolve": _returns(full),
                "subscriptions.setSharedToolkit": _returns(change),
                "subscriptions.seedChoices": _returns([]),
            }
        )
        remote = await _connect(backend)

        info = await remote.toolkit.info()
        await remote.toolkit.merge_preview()
        await remote.toolkit.merge_preview("build-box", "main", {"skills/review": "a"})
        merged = await remote.toolkit.enable({"skills/review": "a"})
        off = await remote.toolkit.disable()
        await remote.toolkit.resolve({"removed:local/codex": "restore"})
        refused = await remote.subscriptions.set_shared_toolkit("build-box", "main", True, {"skills/review": "a"})
        await remote.subscriptions.set_shared_toolkit(None, "work", False)
        await remote.subscriptions.seed_choices(None, AgentKind.CODEX, False)

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        assert sent == [
            ("toolkit.info", None),
            ("toolkit.mergePreview", {}),
            (
                "toolkit.mergePreview",
                {"machineId": "build-box", "joining": "main", "choices": {"skills/review": "a"}},
            ),
            ("toolkit.enable", {"choices": {"skills/review": "a"}}),
            ("toolkit.disable", None),
            ("toolkit.resolve", {"choices": {"removed:local/codex": "restore"}}),
            (
                "subscriptions.setSharedToolkit",
                {"machineId": "build-box", "id": "main", "connected": True, "choices": {"skills/review": "a"}},
            ),
            ("subscriptions.setSharedToolkit", {"id": "work", "connected": False}),
            ("subscriptions.seedChoices", {"agent": "codex", "sharedToolkit": False}),
        ]
        assert info.enabled and merged.done and not off.enabled
        assert refused.error is not None
        await remote.close()

    asyncio.run(run())


def test_the_history_s_calls_send_their_params_and_read_their_answers() -> None:
    async def run() -> None:
        full = FIXTURES["toolkit"]["value"][0]
        backend = FakeBackend(
            {
                api.HELLO: hello_answer(welcome()),
                "toolkit.history": _returns(FIXTURES["toolkit_history"]["value"]),
                "toolkit.change": _returns(FIXTURES["toolkit_change"]["value"]),
                "toolkit.restore": _returns(full),
                "toolkit.undo": _returns(FIXTURES["toolkit_undo"]["value"]),
                "toolkit.clearHistory": _returns(full),
            }
        )
        remote = await _connect(backend)

        page = await remote.toolkit.history(None, 50)
        await remote.toolkit.history("20261117-110000-000-000", 50, "skills/review")
        change = await remote.toolkit.change("20261117-120320-000-000")
        restored = await remote.toolkit.restore("20261117-120320-000-000", "skills/review")
        undone = await remote.toolkit.undo("20261117-120320-000-000")
        cleared = await remote.toolkit.clear_history()

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        assert sent == [
            ("toolkit.history", {"limit": 50}),
            ("toolkit.history", {"before": "20261117-110000-000-000", "limit": 50, "key": "skills/review"}),
            ("toolkit.change", {"id": "20261117-120320-000-000"}),
            ("toolkit.restore", {"id": "20261117-120320-000-000", "key": "skills/review"}),
            ("toolkit.undo", {"id": "20261117-120320-000-000"}),
            ("toolkit.clearHistory", None),
        ]
        assert [record.cause for record in page.records] == [ToolkitHistoryCause.PASS, ToolkitHistoryCause.OFF]
        assert page.next == "20261117-110000-000-000"
        assert page.records[0].folders[1].machine == "Build box"
        texts = change.entries[0].texts
        assert [line.kind for line in texts[0].hunks[0].lines] == [
            ToolkitDiffLineKind.CONTEXT,
            ToolkitDiffLineKind.REMOVED,
            ToolkitDiffLineKind.ADDED,
        ]
        assert texts[1].binary and texts[1].old_size == 3 and texts[1].new_size == 5
        assert texts[2].kind == ToolkitTextKind.HIDDEN_NATIVE
        assert change.can_undo and change.entries[0].in_undo
        assert restored.last_change == "20261117-120320-000-000"
        assert undone.left == ("rules/style",)
        assert cleared.enabled
        await remote.close()

    asyncio.run(run())


def test_a_change_of_the_toolkit_reaches_its_event() -> None:
    async def run() -> None:
        backend = FakeBackend({api.HELLO: hello_answer(welcome())})
        remote = await _connect(backend)
        changes: list[ToolkitInfo] = []
        remote.toolkit_changed.connect(changes.append)

        backend.send({"method": "toolkit.changed", "params": FIXTURES["toolkit"]["value"][0]})
        unknown_kind = {"enabled": True, "counts": [{"kind": "hats", "count": 1}]}
        backend.send({"method": "toolkit.changed", "params": unknown_kind})
        await asyncio.sleep(0.05)

        assert [change.enabled for change in changes] == [True]  # the unknown kind: logged
        await remote.close()

    asyncio.run(run())
