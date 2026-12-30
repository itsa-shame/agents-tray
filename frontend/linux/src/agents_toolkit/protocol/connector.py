"""Opens a connection to the backend (common/AgentsToolkit.Client/BackendConnector.cs, BackendClientOptions.cs).

Its channel if it listens, else (when the options name an executable) a backend started and waited for; then the
hello. A backend of another protocol, or of another build when this client may start one, is told to exit and started
again, once.
"""

from __future__ import annotations

import asyncio
import contextlib
import logging
import os
import subprocess
from collections.abc import Awaitable, Callable
from dataclasses import dataclass
from pathlib import Path
from typing import cast

from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import NONE, obj, to_json
from agents_toolkit.protocol.models import BackendHello, BackendWelcome
from agents_toolkit.protocol.rpc import (
    MAX_MESSAGE_BYTES,
    BackendError,
    BackendErrorCode,
    LineWriter,
    NotificationHandler,
    RpcConnection,
)

_log = logging.getLogger(__name__)

_POLL_EVERY = 0.1
_EXIT_WAIT = 5.0

type Channel = tuple[asyncio.StreamReader, LineWriter]
type ChannelOpener = Callable[[Path], Awaitable[Channel | None]]


@dataclass(frozen=True, slots=True)
class BackendClientOptions:
    """Where a client finds the backend and how it starts one.

    instance_dir: the folder of the backend's lock and channel (the data folder's `backend`).
    client_name: who connects, for the backend's log.
    executable: the backend to start when its channel is not there; None: never start one.
    arguments: the started backend's switches (the CLI's path, made-up data…).
    build: the build of the backend this client ships with; a running backend of another build is restarted.
    """

    instance_dir: Path
    client_name: str
    executable: Path | None = None
    arguments: tuple[str, ...] = ()
    start_timeout: float = 20.0
    build: str | None = None

    @property
    def socket(self) -> Path:
        return self.instance_dir / api.SOCKET_NAME


async def open_unix_channel(socket: Path) -> Channel | None:
    """The backend's Unix socket, or None when nothing listens there."""
    try:
        return await asyncio.open_unix_connection(str(socket), limit=MAX_MESSAGE_BYTES)
    except (FileNotFoundError, ConnectionRefusedError, NotADirectoryError):
        return None


_client_only: set[str] = set()


def keep_from_backend(variable: str) -> None:
    """An environment variable the client set for itself (GTK's renderer): the backend, and so the terminals it opens
    for agents, starts without it."""
    _client_only.add(variable)


def start_detached(executable: Path, arguments: tuple[str, ...]) -> None:
    """Starts the backend in a session of its own, as a child of init: it outlives this client, never a zombie of it."""
    if not executable.is_file():
        raise BackendError(BackendErrorCode.UNAVAILABLE, f"The backend is missing: {executable}")
    environment = {name: value for name, value in os.environ.items() if name not in _client_only}
    try:
        subprocess.run(
            ["/bin/sh", "-c", '"$@" </dev/null >/dev/null 2>&1 &', "sh", str(executable), *arguments],
            cwd=executable.parent,
            check=True,
            timeout=_EXIT_WAIT,
            start_new_session=True,
            env=environment,
        )
    except (OSError, subprocess.SubprocessError) as error:
        raise BackendError(BackendErrorCode.UNAVAILABLE, f"The backend did not start: {error}") from error
    _log.info("backend: started %s", executable)


class BackendConnector:
    def __init__(
        self,
        options: BackendClientOptions,
        open_channel: ChannelOpener = open_unix_channel,
        start: Callable[[Path, tuple[str, ...]], None] = start_detached,
    ) -> None:
        self._options = options
        self._open_channel = open_channel
        self._start = start

    async def connect(self, on_notification: NotificationHandler) -> tuple[RpcConnection, BackendWelcome]:
        """A connection that said hello, with the backend's welcome; BackendError(UNAVAILABLE) when none answers."""
        options = self._options
        attempt = 0
        while True:
            connection = await self._open(on_notification)
            try:
                hello = BackendHello(protocol=api.VERSION, client=options.client_name, build=options.build)
                params = cast(dict[str, object], to_json(obj(BackendHello), hello))
                welcome = await connection.call(api.HELLO, params, obj(BackendWelcome))
            except BaseException:
                await connection.close()
                raise

            other_build = (
                options.executable is not None and options.build is not None and welcome.build != options.build
            )
            if welcome.protocol == api.VERSION and not other_build:
                return connection, welcome

            _log.warning(
                "backend: it speaks protocol %s (build %s), this client %s (%s); starting it again",
                welcome.protocol,
                welcome.build or "?",
                api.VERSION,
                options.build or "?",
            )
            await self._retire(connection)
            if attempt > 0 or options.executable is None:
                raise BackendError(
                    BackendErrorCode.UNAVAILABLE,
                    f"The backend speaks protocol {welcome.protocol}, this client {api.VERSION}.",
                )
            attempt += 1

    async def _open(self, on_notification: NotificationHandler) -> RpcConnection:
        options = self._options
        channel = await self._open_channel(options.socket)
        if channel is None and options.executable is not None:
            self._start(options.executable, options.arguments)
            loop = asyncio.get_running_loop()
            deadline = loop.time() + options.start_timeout
            while channel is None and loop.time() < deadline:
                await asyncio.sleep(_POLL_EVERY)
                channel = await self._open_channel(options.socket)
        if channel is None:
            raise BackendError(BackendErrorCode.UNAVAILABLE, f"No backend listens on {options.socket}.")
        reader, writer = channel
        connection = RpcConnection(reader, writer, on_notification)
        connection.start()
        return connection

    async def _retire(self, connection: RpcConnection) -> None:
        """Tells a backend to exit and waits until it has let the channel go."""
        with contextlib.suppress(BackendError, TimeoutError):
            await asyncio.wait_for(connection.call(api.EXIT, None, NONE), _EXIT_WAIT)
        await connection.close()
        loop = asyncio.get_running_loop()
        deadline = loop.time() + _EXIT_WAIT
        while loop.time() < deadline:
            still = await self._open_channel(self._options.socket)
            if still is None:
                break
            still[1].close()
            await asyncio.sleep(_POLL_EVERY)
        # The channel goes before the process and its lock; a new backend started at once would find the lock taken.
        await asyncio.sleep(_EXIT_WAIT / 5)
