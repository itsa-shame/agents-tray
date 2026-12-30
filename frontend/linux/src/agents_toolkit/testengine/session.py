"""One client connection (Channel/ControlSession.cs): JSON-RPC 2.0 requests in, one JSON object per line; answers and
`journal` notifications out on the same stream. Requests run concurrently (a long wait does not hold up the rest);
writes go out one at a time. `respond` is the request's answer alone, so it is tested without a socket."""

from __future__ import annotations

import asyncio
import json
import logging
import traceback
from collections.abc import Coroutine

from agents_toolkit.testengine import rpc_json
from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.journal import ActionJournal, JournalEntry
from agents_toolkit.testengine.rpc_params import EMPTY, RpcParams, as_object

_log = logging.getLogger(__name__)

LINE_LIMIT = 1 << 20
"""The longest request line read (bytes)."""


def notification(method: str, payload: object) -> dict[str, object]:
    return {"jsonrpc": "2.0", "method": method, "params": payload}


def answer(request_id: object, result: object) -> dict[str, object]:
    return {"jsonrpc": "2.0", "id": request_id, "result": result}


def failure(request_id: object, code: int, message: str, data: object | None = None) -> dict[str, object]:
    error: dict[str, object] = {"code": int(code), "message": message}
    if data is not None:
        error["data"] = data
    return {"jsonrpc": "2.0", "id": request_id, "error": error}


async def respond(line: str, commands: CommandTable) -> dict[str, object] | None:
    """The message to send for one request line: its answer, its error, or None for a notification that succeeded."""
    try:
        message: object = json.loads(line)
    except json.JSONDecodeError as error:
        return failure(None, RpcErrorCode.PARSE_ERROR, str(error))
    request = as_object(message)
    method = request.get("method") if request is not None else None
    if request is None or not isinstance(method, str):
        return failure(None, RpcErrorCode.INVALID_REQUEST, "A request needs a method.")
    has_id = "id" in request
    request_id = request.get("id")
    params = RpcParams(request["params"]) if "params" in request else EMPTY
    try:
        result = await commands.invoke(method, params)
    except EngineError as error:
        return failure(request_id, error.code, error.message, error.data)
    except Exception as error:
        _log.exception("test engine: the request %s failed", method)
        return failure(request_id, RpcErrorCode.INTERNAL_ERROR, str(error), traceback.format_exc())
    return answer(request_id, result) if has_id else None


class ControlSession:
    def __init__(
        self,
        reader: asyncio.StreamReader,
        writer: asyncio.StreamWriter,
        commands: CommandTable,
        journal: ActionJournal,
    ) -> None:
        self._reader = reader
        self._writer = writer
        self._commands = commands
        self._journal = journal
        self._write_gate = asyncio.Lock()
        self._running: set[asyncio.Task[None]] = set()

    async def run(self) -> None:
        unsubscribe = self._journal.subscribe(self._on_journal)
        try:
            while True:
                raw = await self._reader.readline()
                if not raw:
                    break
                line = raw.decode("utf-8", errors="replace").strip()
                if line:
                    self._start(self._handle(line))
        finally:
            unsubscribe()
            # The client went away: what it asked for can no longer be answered.
            for task in tuple(self._running):
                task.cancel()
            self._writer.close()

    def _on_journal(self, entry: JournalEntry) -> None:
        self._start(self._send(notification("journal", entry.to_json())))

    def _start(self, work: Coroutine[object, object, None]) -> None:
        task = asyncio.get_running_loop().create_task(work)
        self._running.add(task)
        task.add_done_callback(self._running.discard)

    async def _handle(self, line: str) -> None:
        message = await respond(line, self._commands)
        if message is not None:
            await self._send(message)

    async def _send(self, message: dict[str, object]) -> None:
        data = (rpc_json.dumps(message) + "\n").encode("utf-8")
        async with self._write_gate:
            try:
                self._writer.write(data)
                await self._writer.drain()
            except (ConnectionError, RuntimeError) as error:
                _log.debug("test engine: could not write to a client that went away: %s", error)
