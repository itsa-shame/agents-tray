"""One JSON-RPC 2.0 connection to the backend, a message per line (common/AgentsTray.Protocol/Rpc/RpcConnection.cs).

Requests are answered by id; a notification goes to the handler in the order it came, before any later message. When
the stream ends every call still waiting fails with BackendErrorCode.UNAVAILABLE.
"""

from __future__ import annotations

import asyncio
import contextlib
import enum
import json
import logging
from collections.abc import Callable, Mapping
from typing import Any, Protocol, cast

from agents_tray.protocol._wire import Codec, WireError

_log = logging.getLogger(__name__)

MAX_MESSAGE_BYTES = 32 * 1024 * 1024
"""The longest message read: the history list is the largest answer."""

_VERSION = "2.0"
_METHOD_NOT_FOUND = -32601


class BackendErrorCode(enum.StrEnum):
    """Why a backend call failed (common/AgentsTray.Protocol/BackendErrorCode.cs)."""

    STORAGE = "storage"
    TOKEN_PROTECTION = "tokenProtection"
    NETWORK = "network"
    INVALID_ARGUMENT = "invalidArgument"
    FAILED = "failed"
    MACHINE_UNAVAILABLE = "machineUnavailable"
    """The call named a machine the backend cannot act on (not this computer); nothing was done."""
    UNSUPPORTED = "unsupported"
    """The backend cannot do this where it runs (a server has no desktop, or lacks OpenSSL); nothing was done."""
    UNAVAILABLE = "unavailable"


class BackendError(Exception):
    """A call the backend refused or failed, or a backend that could not be reached (C#'s BackendException)."""

    def __init__(self, code: BackendErrorCode, message: str) -> None:
        super().__init__(message)
        self.code = code
        self.message = message


class LineWriter(Protocol):
    """What the connection needs of asyncio.StreamWriter."""

    def write(self, data: bytes) -> None: ...

    async def drain(self) -> None: ...

    def close(self) -> None: ...


type NotificationHandler = Callable[[str, object], None]


def gone() -> BackendError:
    return BackendError(BackendErrorCode.UNAVAILABLE, "The backend closed the connection.")


def _error_of(error: object) -> BackendError:
    entries = cast(dict[str, object], error) if isinstance(error, dict) else {}
    message = entries.get("message")
    data = entries.get("data")
    kind = cast(dict[str, object], data).get("kind") if isinstance(data, dict) else None
    code = BackendErrorCode.FAILED
    if isinstance(kind, str):
        # C# parses the kind ignoring case.
        code = next((member for member in BackendErrorCode if member.value.lower() == kind.lower()), code)
    return BackendError(code, message if isinstance(message, str) else "The backend failed.")


class RpcConnection:
    def __init__(
        self, reader: asyncio.StreamReader, writer: LineWriter, on_notification: NotificationHandler | None = None
    ) -> None:
        self._reader = reader
        self._writer = writer
        self._on_notification = on_notification
        self._pending: dict[int, asyncio.Future[object]] = {}
        self._next_id = 0
        self._closed = asyncio.Event()
        self._writing = asyncio.Lock()
        self._read_task: asyncio.Task[None] | None = None

    @property
    def closed(self) -> bool:
        """The peer has gone (the stream ended or failed) or the connection was closed."""
        return self._closed.is_set()

    def start(self) -> None:
        """Starts reading; once."""
        if self._read_task is None:
            self._read_task = asyncio.get_running_loop().create_task(self._read_loop())

    async def wait_closed(self) -> None:
        await self._closed.wait()

    async def call[T](self, method: str, params: Mapping[str, object] | None, result: Codec[T]) -> T:
        """A request; its result read with `result`, its error raised as a BackendError."""
        answer = await self._call_raw(method, params)
        try:
            return result.decode(answer, method)
        except WireError as error:
            raise BackendError(BackendErrorCode.FAILED, f"{method}: the answer does not read: {error}") from error

    async def notify(self, method: str, params: Mapping[str, object] | None) -> None:
        """A notification: sent, never answered."""
        await self._send({"method": method, **({"params": params} if params is not None else {})})

    async def close(self) -> None:
        if self._read_task is not None and not self._read_task.done():
            self._read_task.cancel()
            with contextlib.suppress(asyncio.CancelledError):
                await self._read_task
        self._close()

    async def _call_raw(self, method: str, params: Mapping[str, object] | None) -> object:
        if self.closed:
            raise gone()
        self._next_id += 1
        request_id = self._next_id
        answer: asyncio.Future[object] = asyncio.get_running_loop().create_future()
        self._pending[request_id] = answer
        try:
            message: dict[str, object] = {"id": request_id, "method": method}
            if params is not None:
                message["params"] = params
            await self._send(message)
            return await answer
        finally:
            self._pending.pop(request_id, None)

    async def _send(self, message: Mapping[str, object]) -> None:
        line = json.dumps({"jsonrpc": _VERSION, **message}, ensure_ascii=False, separators=(",", ":")) + "\n"
        async with self._writing:
            if self.closed:
                raise gone()
            try:
                self._writer.write(line.encode("utf-8"))
                await self._writer.drain()
            except (ConnectionError, OSError) as error:
                self._close()
                raise gone() from error

    async def _read_loop(self) -> None:
        try:
            while True:
                line = await self._reader.readline()
                if not line:
                    break
                if line.strip():
                    await self._receive(line)
        except (ConnectionError, OSError, ValueError, asyncio.LimitOverrunError, asyncio.IncompleteReadError):
            # The peer went, or a line was longer than MAX_MESSAGE_BYTES: either way it is over.
            pass
        finally:
            self._close()

    async def _receive(self, line: bytes) -> None:
        try:
            message: object = json.loads(line)
        except ValueError:
            _log.warning("backend: a message is not JSON")
            return
        if not isinstance(message, dict):
            return
        entries = cast(dict[str, Any], message)
        method = entries.get("method")
        message_id = entries.get("id")
        if isinstance(method, str):
            if message_id is None:
                self._notify(method, entries.get("params"))
            else:
                # The backend asks clients nothing: any request is a method this client does not have.
                await self._send(
                    {"id": message_id, "error": {"code": _METHOD_NOT_FOUND, "message": f"Unknown method {method}."}}
                )
            return
        if (
            isinstance(message_id, int)
            and (waiting := self._pending.get(message_id)) is not None
            and not waiting.done()
        ):
            if "error" in entries:
                waiting.set_exception(_error_of(entries["error"]))
            else:
                waiting.set_result(entries.get("result"))

    def _notify(self, method: str, params: object) -> None:
        if self._on_notification is None:
            return
        try:
            self._on_notification(method, params)
        except Exception:
            _log.exception("backend: the %s notification failed", method)

    def _close(self) -> None:
        if self._closed.is_set():
            return
        self._closed.set()
        for waiting in self._pending.values():
            if not waiting.done():
                waiting.set_exception(gone())
        with contextlib.suppress(Exception):
            self._writer.close()
