"""One tray app per user and data folder (backend/src/AgentsToolkit.Core/Instance/SingleInstance.cs, InstanceClient.cs).

The first instance holds an exclusive lock on `<instance>/app.lock` (flock, as .NET's FileShare.None does on Linux, so
the MAUI client and this one see each other's lock) and listens on `<instance>/app.sock` (folder 0700, socket 0600). A
later start sends "show" (open the card) or "exit" (the installers use it) and quits. Each connection is served on its
own, so a client that goes quiet holds up nobody.
"""

from __future__ import annotations

import asyncio
import contextlib
import fcntl
import logging
import os
import socket
from collections.abc import Callable
from pathlib import Path
from typing import IO

from agents_toolkit.instance.protocol import (
    LOCK_NAME,
    MAX_REQUEST_BYTES,
    REQUEST_TIMEOUT,
    SOCKET_NAME,
    InstanceMessage,
    decode,
    encode,
)

_log = logging.getLogger(__name__)
_BACKLOG = 8


class SingleInstance:
    def __init__(self, lock: IO[bytes], listener: socket.socket, socket_path: Path) -> None:
        self._lock = lock
        self._listener = listener
        self._socket_path = socket_path
        self._server: asyncio.Server | None = None

    @staticmethod
    def try_acquire(directory: Path) -> SingleInstance | None:
        """None when another instance runs; OSError when the lock is ours but the channel cannot be listened on."""
        directory.mkdir(parents=True, exist_ok=True)
        lock = (directory / LOCK_NAME).open("a+b")
        try:
            fcntl.flock(lock.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            lock.close()
            return None
        try:
            listener, path = _listen(directory)
        except OSError:
            lock.close()
            raise
        return SingleInstance(lock, listener, path)

    async def serve(self, deliver: Callable[[InstanceMessage], None]) -> None:
        """Hands every request to `deliver` on the main loop, from now until close."""

        async def handle(reader: asyncio.StreamReader, writer: asyncio.StreamWriter) -> None:
            try:
                line = await asyncio.wait_for(reader.readline(), REQUEST_TIMEOUT)
                message = decode(line.decode("utf-8", "replace")) if len(line) <= MAX_REQUEST_BYTES else None
                if message is not None:
                    deliver(message)
            except (TimeoutError, OSError, ValueError, asyncio.LimitOverrunError):
                pass  # A client that hung up or went quiet.
            finally:
                writer.close()

        self._server = await asyncio.start_unix_server(handle, sock=self._listener, limit=MAX_REQUEST_BYTES + 1)

    def close(self) -> None:
        if self._server is not None:
            self._server.close()
        with contextlib.suppress(OSError):
            self._listener.close()
        with contextlib.suppress(OSError):
            self._socket_path.unlink(missing_ok=True)
        with contextlib.suppress(OSError):
            self._lock.close()


def _listen(directory: Path) -> tuple[socket.socket, Path]:
    path = directory / SOCKET_NAME
    os.chmod(directory, 0o700)
    # The listener holds the folder's lock, so a socket file left by one that crashed is stale.
    path.unlink(missing_ok=True)
    listener = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
    try:
        listener.bind(str(path))
        os.chmod(path, 0o600)
        listener.listen(_BACKLOG)
        listener.setblocking(False)
    except OSError:
        listener.close()
        raise
    return listener, path


def signal(directory: Path, message: InstanceMessage) -> bool:
    """Tells the running instance; False when nothing listens (a crashed app's socket file)."""
    path = directory / SOCKET_NAME
    if not path.exists():
        return False
    with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as client:
        client.settimeout(REQUEST_TIMEOUT)
        try:
            client.connect(str(path))
            client.sendall(encode(message))
        except OSError as error:
            _log.warning("instance: could not tell the running app %s (%s)", message.value, error)
            return False
    return True
