"""The card's scans (presentation/card/card_scans.py): one at a time, none asked for lost, and a just-connected
server's agents shown from the backend's `state.changed` alone, without timers."""

from __future__ import annotations

import asyncio
import json
from pathlib import Path
from typing import Any

import pytest

from agents_toolkit.domain import sessions
from agents_toolkit.presentation.card.card_scans import CardScans, connected_ids, newly_connected
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import from_json, list_of, obj, to_json
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import AgentKind, Machine, MachineConnectionState, PublishedState, SessionsSnapshot
from support.fake_backend import FakeBackend, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
SERVER = "build-server"


def _machines(state: MachineConnectionState) -> tuple[Machine, ...]:
    machines: list[dict[str, Any]] = json.loads(json.dumps(FIXTURES["machines"]["value"]))
    machines[1]["connection"] = {"state": state.value, "since": "2026-11-17T12:00:20+00:00"}
    return from_json(list_of(obj(Machine)), machines)


def _snapshot(with_server: bool) -> dict[str, Any]:
    """The fixture's scan: with the server's part, or as the backend answers before the server's first answer."""
    value: dict[str, Any] = json.loads(json.dumps(FIXTURES["sessions"]["value"]))
    if not with_server:
        value["servers"] = []
        value["sessions"] = [s for s in value["sessions"] if "machineId" not in s]
    return value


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


async def _settle() -> None:
    for _ in range(20):
        await asyncio.sleep(0.01)


def test_a_scan_asked_for_while_one_runs_is_run_once_more_right_after_it() -> None:
    async def run() -> None:
        started: list[int] = []
        gate = asyncio.Event()

        async def scan() -> None:
            started.append(len(started))
            if len(started) == 1:
                await gate.wait()

        scans = CardScans(scan)
        first = asyncio.create_task(scans.request())
        await asyncio.sleep(0)
        assert scans.running
        await scans.request()
        await scans.request()
        assert started == [0]
        gate.set()
        await first

        assert started == [0, 1]
        assert not scans.running

    asyncio.run(run())


def test_the_timer_s_scan_is_dropped_while_one_runs_and_runs_when_none_does() -> None:
    async def run() -> None:
        started: list[int] = []
        gate = asyncio.Event()

        async def scan() -> None:
            started.append(len(started))
            if len(started) == 1:
                await gate.wait()

        scans = CardScans(scan)
        first = asyncio.create_task(scans.request())
        await asyncio.sleep(0)
        await scans.tick()
        gate.set()
        await first
        assert started == [0]

        await scans.tick()
        assert started == [0, 1]

    asyncio.run(run())


def test_a_failing_scan_leaves_the_next_request_free_to_run() -> None:
    async def run() -> None:
        calls: list[int] = []

        async def scan() -> None:
            calls.append(1)
            if len(calls) == 1:
                raise RuntimeError("the display went away")

        scans = CardScans(scan)
        with pytest.raises(RuntimeError):
            await scans.request()
        await scans.request()

        assert len(calls) == 2
        assert not scans.running

    asyncio.run(run())


def test_only_a_server_that_was_not_connected_before_asks_for_a_scan() -> None:
    connected = _machines(MachineConnectionState.CONNECTED)
    connecting = _machines(MachineConnectionState.CONNECTING)

    assert connected_ids(connected) == frozenset({SERVER})
    assert connected_ids(connecting) == frozenset()
    assert newly_connected(frozenset(), connected)
    assert not newly_connected(frozenset({SERVER}), connected)
    assert not newly_connected(frozenset(), connecting)


def test_a_just_connected_server_s_agents_show_from_state_changed_without_timers() -> None:
    """The backend's answer to the scan that starts the server's read comes before the server's own answer, which the
    backend announces with `state.changed` while that scan is still on its way: the card scans once more right after
    it and shows the server's agents. No timer runs in this test."""

    async def run() -> None:
        published = to_json(obj(PublishedState), from_json(obj(PublishedState), FIXTURES["published"]["value"]))
        backend = FakeBackend({api.HELLO: hello_answer(welcome())})
        scans_answered: list[bool] = []

        def scan_answer(_: dict[str, Any]) -> object:
            first = not scans_answered
            scans_answered.append(first)
            if first:
                # The server's first answer reaches the backend now: state.changed goes out before this scan's answer.
                backend.send({"method": api.STATE_CHANGED, "params": published})
            return _snapshot(with_server=not first)

        backend.handlers[api.SESSIONS_SCAN] = scan_answer
        remote = await _connect(backend)
        shown: list[SessionsSnapshot] = []
        scans = CardScans(lambda: _scan_into(remote, shown))
        before: list[frozenset[str]] = [frozenset()]
        requests: list[asyncio.Task[None]] = []

        def request() -> None:
            requests.append(asyncio.get_running_loop().create_task(scans.request()))

        def machines_changed(machines: tuple[Machine, ...]) -> None:
            if newly_connected(before[0], machines):
                request()
            before[0] = connected_ids(machines)

        remote.machines_changed.connect(lambda change: machines_changed(change.machines))
        remote.state.changed.connect(request)

        machines = to_json(list_of(obj(Machine)), _machines(MachineConnectionState.CONNECTED))
        backend.send({"method": api.MACHINES_CHANGED, "params": {"machines": machines}})
        await _settle()
        await asyncio.gather(*requests)

        assert len(requests) == 2
        assert scans_answered == [True, False]
        last = shown[-1]
        assert [server.machine_id for server in last.servers] == [SERVER]
        assert last.servers[0].installed == (AgentKind.CLAUDE, AgentKind.CODEX)
        assert any(session.machine_id == SERVER for session in last.sessions)
        await remote.close()

    asyncio.run(run())


async def _scan_into(remote: RemoteBackend, shown: list[SessionsSnapshot]) -> None:
    shown.append(await remote.sessions.scan(sessions.sessions_query(True)))
