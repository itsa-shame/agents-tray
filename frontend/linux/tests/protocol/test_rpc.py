from __future__ import annotations

import asyncio
from pathlib import Path

import pytest

from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import INT, NONE, STR, list_of, obj, to_json
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import HelperSilence, Language, LaunchSettled, LaunchSettlement, PublishedState
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode, RpcConnection
from support.fake_backend import NO_ANSWER, FakeBackend, hello_answer, welcome

LAUNCH = "0123456789abcdef0123456789abcdef"


def test_a_call_sends_named_params_and_reads_the_result() -> None:
    async def run() -> None:
        backend = FakeBackend({"sessions.recentFolders": lambda request: ["/a", "/b"][: request["params"]["max"]]})
        connection = RpcConnection(*backend.channel)
        connection.start()

        folders = await connection.call("sessions.recentFolders", {"max": 1}, list_of(STR))

        assert folders == ("/a",)
        assert backend.received[0] == {
            "jsonrpc": "2.0",
            "id": 1,
            "method": "sessions.recentFolders",
            "params": {"max": 1},
        }

    asyncio.run(run())


def test_a_refusal_carries_the_backend_s_error_code() -> None:
    def refuse(_: object) -> object:
        raise ValueError("Storage")

    async def run() -> None:
        backend = FakeBackend({"settings.apply": refuse})
        connection = RpcConnection(*backend.channel)
        connection.start()

        with pytest.raises(BackendError) as raised:
            await connection.call("settings.apply", {}, NONE)

        assert raised.value.code is BackendErrorCode.STORAGE
        assert raised.value.message == "refused"

    asyncio.run(run())


def test_a_server_mode_refusal_reads_as_unsupported() -> None:
    def refuse(_: object) -> object:
        raise ValueError("unsupported")

    async def run() -> None:
        backend = FakeBackend({"launch.apps": refuse})
        connection = RpcConnection(*backend.channel)
        connection.start()

        with pytest.raises(BackendError) as raised:
            await connection.call("launch.apps", {"fresh": True}, NONE)

        assert raised.value.code is BackendErrorCode.UNSUPPORTED

    asyncio.run(run())


def test_a_waiting_call_fails_as_unavailable_when_the_backend_goes() -> None:
    async def run() -> None:
        backend = FakeBackend({"slow": lambda _: NO_ANSWER})
        connection = RpcConnection(*backend.channel)
        connection.start()
        call = asyncio.ensure_future(connection.call("slow", None, INT))
        await asyncio.sleep(0.01)
        backend.hang_up()

        with pytest.raises(BackendError) as raised:
            await call

        assert raised.value.code is BackendErrorCode.UNAVAILABLE
        assert connection.closed

    asyncio.run(run())


def test_notifications_arrive_in_order_and_a_request_is_answered_as_unknown() -> None:
    async def run() -> None:
        seen: list[tuple[str, object]] = []
        backend = FakeBackend()
        connection = RpcConnection(
            *backend.channel, on_notification=lambda method, params: seen.append((method, params))
        )
        connection.start()

        backend.send({"method": "state.changed", "params": {"n": 1}})
        backend.send({"method": "launch.scriptFailed", "params": {"n": 2}})
        backend.send({"id": 7, "method": "client.question"})
        await asyncio.sleep(0.05)

        assert seen == [("state.changed", {"n": 1}), ("launch.scriptFailed", {"n": 2})]
        assert backend.received[-1]["id"] == 7
        assert backend.received[-1]["error"]["code"] == -32601

    asyncio.run(run())


def _options(executable: Path | None = Path("/opt/agents-toolkit/agents-toolkit-backend")) -> BackendClientOptions:
    return BackendClientOptions(
        instance_dir=Path("/home/user/.local/share/AgentsToolkit/backend"),
        client_name="agents-toolkit",
        executable=executable,
        arguments=("--cli", "/opt/agents-toolkit/agents-toolkit-cli"),
        start_timeout=2.0,
        build="b1",
    )


def test_a_missing_backend_is_started_and_waited_for_then_greeted() -> None:
    async def run() -> None:
        started: list[tuple[Path, tuple[str, ...]]] = []
        backend: FakeBackend | None = None

        async def open_channel(_: Path) -> Channel | None:
            return backend.channel if backend is not None and started else None

        def start(executable: Path, arguments: tuple[str, ...]) -> None:
            nonlocal backend
            started.append((executable, arguments))
            backend = FakeBackend({api.HELLO: hello_answer(welcome())})

        connector = BackendConnector(_options(), open_channel, start)
        connection, answer = await connector.connect(lambda _method, _params: None)

        assert started == [
            (Path("/opt/agents-toolkit/agents-toolkit-backend"), ("--cli", "/opt/agents-toolkit/agents-toolkit-cli"))
        ]
        assert answer.build == "b1"
        assert backend is not None
        assert backend.received[0]["params"] == {"protocol": api.VERSION, "client": "agents-toolkit", "build": "b1"}
        await connection.close()

    asyncio.run(run())


def test_a_backend_of_another_build_is_told_to_exit_and_started_again() -> None:
    async def run() -> None:
        old = FakeBackend({api.HELLO: hello_answer(welcome(build="b0")), api.EXIT: lambda _: None})
        backends = [old]
        started: list[Path] = []

        async def open_channel(_: Path) -> Channel | None:
            if backends and backends[0] is old and old.client_writer.closed:
                backends.pop(0)  # the old one let the channel go
            return backends[0].channel if backends else None

        def start(executable: Path, _arguments: tuple[str, ...]) -> None:
            started.append(executable)
            backends.append(FakeBackend({api.HELLO: hello_answer(welcome(build="b1"))}))

        connector = BackendConnector(_options(), open_channel, start)
        connection, answer = await connector.connect(lambda _method, _params: None)

        assert [request["method"] for request in old.received] == [api.HELLO, api.EXIT]
        assert started == [Path("/opt/agents-toolkit/agents-toolkit-backend")]
        assert answer.build == "b1"
        await connection.close()

    asyncio.run(run())


def test_no_backend_and_nothing_to_start_is_unavailable() -> None:
    async def run() -> None:
        async def open_channel(_: Path) -> Channel | None:
            return None

        connector = BackendConnector(_options(executable=None), open_channel)
        with pytest.raises(BackendError) as raised:
            await connector.connect(lambda _method, _params: None)
        assert raised.value.code is BackendErrorCode.UNAVAILABLE

    asyncio.run(run())


def test_the_mirror_follows_state_changed_and_a_lost_connection_is_made_again() -> None:
    async def run() -> None:
        first = FakeBackend({api.HELLO: hello_answer(welcome())})
        second = FakeBackend(
            {api.HELLO: hello_answer(welcome(language=Language.RU)), api.SESSIONS_RECENT_FOLDERS: lambda _: ["/x"]}
        )
        channels = [first, second]

        async def open_channel(_: Path) -> Channel | None:
            return channels[0].channel if channels else None

        remote = await RemoteBackend.connect(
            _options(), BackendConnector(_options(), open_channel, lambda _e, _a: None)
        )
        changes: list[Language] = []
        remote.state.changed.connect(lambda: changes.append(remote.state.config.language))
        reconnects: list[bool] = []
        remote.reconnected.connect(lambda: reconnects.append(True))

        state = PublishedState(config=welcome(language=Language.RU).state.config, accounts=remote.state.accounts)
        first.send({"method": api.STATE_CHANGED, "params": to_json(obj(PublishedState), state)})
        await asyncio.sleep(0.02)
        channels.pop(0)
        first.hang_up()
        await asyncio.sleep(0.02)
        folders = await remote.sessions.recent_folders(5)

        assert changes == [Language.RU, Language.RU]
        assert reconnects == [True]
        assert folders == ("/x",)
        assert remote.state.info.saves_changes
        await remote.close()

    asyncio.run(run())


def test_a_settled_launch_and_a_silent_helper_reach_their_events() -> None:
    async def run() -> None:
        backend = FakeBackend({api.HELLO: hello_answer(welcome())})

        async def open_channel(_: Path) -> Channel | None:
            return backend.channel

        remote = await RemoteBackend.connect(
            _options(), BackendConnector(_options(), open_channel, lambda _e, _a: None)
        )
        settled: list[LaunchSettled] = []
        silent: list[HelperSilence] = []
        remote.launch_settled.connect(settled.append)
        remote.helper_silent.connect(silent.append)

        backend.send({"method": api.HELPER_SILENT, "params": {"appId": "nvim", "folder": "/s", "launch": LAUNCH}})
        backend.send({"method": api.LAUNCH_SETTLED, "params": {"launch": LAUNCH, "settlement": "dropped"}})
        backend.send({"method": api.LAUNCH_SETTLED, "params": {"launch": LAUNCH, "settlement": "sideways"}})
        await asyncio.sleep(0.05)

        assert silent == [HelperSilence(app_id="nvim", folder="/s", launch=LAUNCH)]
        assert settled == [LaunchSettled(launch=LAUNCH, settlement=LaunchSettlement.DROPPED)]  # the unknown one: logged
        await remote.close()

    asyncio.run(run())
