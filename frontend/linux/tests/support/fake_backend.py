"""A backend in memory: the client's channel on one side, scripted answers on the other."""

from __future__ import annotations

import asyncio
import json
from collections.abc import Callable
from typing import Any, cast

from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import obj, to_json
from agents_toolkit.protocol.models import (
    AccountsState,
    AgentKind,
    AppConfig,
    BackendInfo,
    BackendWelcome,
    HistoryFolders,
    Hotkeys,
    Language,
    LaunchMethods,
    PublishedState,
    TerminalTarget,
)

type Handler = Callable[[dict[str, Any]], object]

NO_ANSWER = object()
"""A handler's result for a request the backend never answers."""


class _Writer:
    """The client's StreamWriter: what it writes arrives in the backend's reader."""

    def __init__(self, sink: asyncio.StreamReader) -> None:
        self._sink = sink
        self.closed = False

    def write(self, data: bytes) -> None:
        if not self.closed:
            self._sink.feed_data(data)

    async def drain(self) -> None:
        await asyncio.sleep(0)

    def close(self) -> None:
        if not self.closed:
            self.closed = True
            self._sink.feed_eof()


def config(language: Language = Language.EN) -> AppConfig:
    return AppConfig(
        language=language,
        home="/home/user",
        terminal=TerminalTarget.NEW_WINDOW,
        default_agent=AgentKind.CLAUDE,
        hotkeys=Hotkeys(),
        tiles={},
        history=HistoryFolders(),
        pinned_sessions=(),
        versions={},
        launch_configs={},
        launch_methods=LaunchMethods(subscriptions=()),
    )


def welcome(protocol: int = api.VERSION, build: str | None = "b1", language: Language = Language.EN) -> BackendWelcome:
    accounts = AccountsState(
        accounts=(),
        default_account_id="main",
        default_codex_account_id="codex",
        default_antigravity_account_id="antigravity",
    )
    return BackendWelcome(
        protocol=protocol,
        info=BackendInfo(data_dir="/home/user/.local/share/AgentsToolkit", saves_changes=True),
        state=PublishedState(config=config(language), accounts=accounts),
        build=build,
    )


class FakeBackend:
    """Answers each request with `handlers[method](request)`; a ValueError(kind) is answered as an error."""

    def __init__(self, handlers: dict[str, Handler] | None = None) -> None:
        self.handlers: dict[str, Handler] = handlers or {}
        self.received: list[dict[str, Any]] = []
        self._client_reader = asyncio.StreamReader()
        self._backend_reader = asyncio.StreamReader()
        self.client_writer = _Writer(self._backend_reader)
        self._serving = asyncio.get_running_loop().create_task(self._serve())

    @property
    def channel(self) -> tuple[asyncio.StreamReader, _Writer]:
        return self._client_reader, self.client_writer

    def send(self, message: dict[str, object]) -> None:
        self._client_reader.feed_data((json.dumps({"jsonrpc": "2.0", **message}) + "\n").encode())

    def hang_up(self) -> None:
        self._client_reader.feed_eof()

    async def _serve(self) -> None:
        while line := await self._backend_reader.readline():
            request = cast(dict[str, Any], json.loads(line))
            self.received.append(request)
            if "id" not in request or "method" not in request:
                continue
            handler = self.handlers.get(request["method"])
            if handler is None:
                self.send({"id": request["id"], "error": {"code": -32601, "message": "unknown"}})
                continue
            try:
                result = handler(request)
                if result is not NO_ANSWER:
                    self.send({"id": request["id"], "result": result})
            except ValueError as error:
                self.send(
                    {"id": request["id"], "error": {"code": -32000, "message": "refused", "data": {"kind": str(error)}}}
                )


def hello_answer(answer: BackendWelcome) -> Handler:
    return lambda _: to_json(obj(BackendWelcome), answer)
