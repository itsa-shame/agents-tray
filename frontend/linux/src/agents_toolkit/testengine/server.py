"""Listens for clients on the control folder's Unix socket (the kind the app's single instance uses) and serves each
in a ControlSession (Channel/ControlServer.cs, Storage/EngineAnnouncement.cs).

The socket is bound at once, so a folder whose socket cannot be taken stops the app before its UI starts (a test
build started for a test must not run undriven); once the loop serves it, `engine.json` announces the protocol, the
pid, the address and the methods. The file is replaced in one step, so it is never read half written.
"""

from __future__ import annotations

import asyncio
import contextlib
import logging
import os
import socket
from collections.abc import Iterable
from pathlib import Path

from agents_toolkit.testengine import rpc_json
from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.journal import ActionJournal
from agents_toolkit.testengine.session import LINE_LIMIT, ControlSession

_log = logging.getLogger(__name__)

SOCKET_NAME = "app.sock"
"""UnixSocketTransport.DefaultSocketName."""
ANNOUNCEMENT = "engine.json"
_BACKLOG = 8


def write_announcement(control_dir: Path, protocol: int, address: str, methods: Iterable[str]) -> Path:
    path = control_dir / ANNOUNCEMENT
    announcement = {"protocol": protocol, "pid": os.getpid(), "address": address, "methods": sorted(methods)}
    temporary = path.with_name(f".{ANNOUNCEMENT}.{os.getpid()}.tmp")
    temporary.write_text(rpc_json.dumps(announcement), encoding="utf-8")
    os.replace(temporary, path)
    return path


class ControlServer:
    def __init__(self, control_dir: Path, commands: CommandTable, journal: ActionJournal, protocol: int) -> None:
        self._control_dir = control_dir
        self._commands = commands
        self._journal = journal
        self._protocol = protocol
        self._listener: socket.socket | None = None
        self._server: asyncio.Server | None = None
        self.address = str(control_dir / SOCKET_NAME)

    def bind(self) -> None:
        """Takes the socket; raises OSError when it cannot."""
        self._control_dir.mkdir(parents=True, exist_ok=True)
        with contextlib.suppress(FileNotFoundError):
            os.unlink(self.address)
        listener = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
        try:
            listener.bind(self.address)
            listener.listen(_BACKLOG)
            listener.setblocking(False)
        except OSError:
            listener.close()
            raise
        self._listener = listener

    async def serve(self) -> None:
        """Serves clients on the bound socket and announces it."""
        if self._listener is None:
            raise RuntimeError("bind the control socket first")
        self._server = await asyncio.start_unix_server(self._serve_client, sock=self._listener, limit=LINE_LIMIT)
        write_announcement(self._control_dir, self._protocol, self.address, self._commands.methods)
        _log.info("test engine: listening on %s", self.address)

    def close(self) -> None:
        if self._server is not None:
            self._server.close()
            self._server = None
        elif self._listener is not None:
            self._listener.close()
        self._listener = None
        with contextlib.suppress(FileNotFoundError):
            os.unlink(self.address)

    async def _serve_client(self, reader: asyncio.StreamReader, writer: asyncio.StreamWriter) -> None:
        try:
            await ControlSession(reader, writer, self._commands, self._journal).run()
        except (ConnectionError, asyncio.IncompleteReadError, asyncio.LimitOverrunError, ValueError) as error:
            _log.debug("test engine: a client connection ended: %s", error)
