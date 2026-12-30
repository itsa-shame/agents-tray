"""A server's sessions in the tray's tmux (protocol 4, fields and a method added without a version change): a session's
launch and detached mark, the local runner's process in a focus outcome, `sessions.attach`
(Common/AgentsToolkit.Protocol.Tests/Json/Samples.cs: the sessions and focusOutcomes samples)."""

from __future__ import annotations

import asyncio
import dataclasses
import json
from pathlib import Path
from typing import Any, cast

import pytest

from agents_toolkit.domain import sessions
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import from_json, list_of, obj, to_json
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import ActiveSession, LaunchOutcomeStarted, SessionFocusOutcome, SessionsSnapshot
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode
from support.fake_backend import FakeBackend, Handler, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
SERVER = "build-server"
LAUNCH = "0123456789abcdef0123456789abcdef"


def test_the_new_methods_have_the_backend_s_names() -> None:
    assert api.SESSIONS_ATTACH == "sessions.attach"


def test_a_server_s_session_in_the_tray_s_tmux_names_its_launch_and_may_be_detached() -> None:
    local, server, headless = from_json(obj(SessionsSnapshot), FIXTURES["sessions"]["value"]).sessions

    assert (server.machine_id, server.launch, server.detached) == (SERVER, LAUNCH, True)
    assert sessions.is_detached(server)
    assert not sessions.is_detached(dataclasses.replace(server, detached=None))
    assert (local.launch, local.detached) == (None, None)
    assert not sessions.is_detached(local)
    written = cast(dict[str, object], to_json(obj(ActiveSession), local))
    assert "launch" not in written
    assert "detached" not in written
    assert "headless" not in written
    assert (sessions.is_headless(headless), sessions.is_headless(local)) == (True, False)


def test_a_focus_outcome_names_the_local_runner_s_process_only_when_the_client_brings_it_forward() -> None:
    handled, not_handled, shown_here = from_json(list_of(obj(SessionFocusOutcome)), FIXTURES["focus_outcomes"]["value"])

    assert (handled.handled, handled.window, handled.local_pid) == (True, 2753736, None)
    assert not_handled == SessionFocusOutcome(handled=False)
    assert shown_here == SessionFocusOutcome(handled=False, local_pid=52010)
    assert "localPid" not in cast(dict[str, object], to_json(obj(SessionFocusOutcome), not_handled))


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


def _refuse(kind: BackendErrorCode) -> Handler:
    def handler(_: dict[str, Any]) -> object:
        raise ValueError(kind.value)

    return handler


def test_attach_names_the_machine_and_the_pid_and_answers_as_a_launch() -> None:
    async def run() -> None:
        started = _returns({"kind": "started", "launchId": LAUNCH})
        backend = FakeBackend({api.HELLO: hello_answer(welcome()), api.SESSIONS_ATTACH: started})
        remote = await _connect(backend)

        outcome = await remote.sessions.attach(SERVER, 41004)

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        assert sent == [("sessions.attach", {"machineId": SERVER, "pid": 41004})]
        assert outcome == LaunchOutcomeStarted(launch_id=LAUNCH)
        await remote.close()

    asyncio.run(run())


@pytest.mark.parametrize("kind", [BackendErrorCode.MACHINE_UNAVAILABLE, BackendErrorCode.INVALID_ARGUMENT])
def test_attach_s_refusals_come_as_backend_errors(kind: BackendErrorCode) -> None:
    async def run() -> None:
        backend = FakeBackend({api.HELLO: hello_answer(welcome()), api.SESSIONS_ATTACH: _refuse(kind)})
        remote = await _connect(backend)

        with pytest.raises(BackendError) as refused:
            await remote.sessions.attach(SERVER, 41004)

        assert refused.value.code is kind
        await remote.close()

    asyncio.run(run())
