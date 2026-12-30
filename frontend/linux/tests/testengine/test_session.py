from __future__ import annotations

import asyncio
import json
import os
from pathlib import Path

from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.rpc_params import RpcParams
from agents_toolkit.testengine.server import ANNOUNCEMENT, write_announcement
from agents_toolkit.testengine.session import respond


async def echo(params: RpcParams) -> object:
    return {"text": params.string("text")}


async def refuse(_params: RpcParams) -> object:
    raise EngineError(RpcErrorCode.NOT_FOUND, "Nothing matches card-gone.", {"windows": {}})


async def crash(_params: RpcParams) -> object:
    raise LookupError("broken")


TABLE = CommandTable().add("echo", echo).add("refuse", refuse).add("crash", crash)


def answer(line: str) -> dict[str, object] | None:
    return asyncio.run(respond(line, TABLE))


def test_a_request_gets_its_result_under_its_id() -> None:
    assert answer('{"jsonrpc":"2.0","id":7,"method":"echo","params":{"text":"hi"}}') == {
        "jsonrpc": "2.0",
        "id": 7,
        "result": {"text": "hi"},
    }


def test_a_notification_that_succeeds_gets_no_answer() -> None:
    assert answer('{"jsonrpc":"2.0","method":"echo","params":{"text":"hi"}}') is None


def test_each_failure_answers_with_its_code() -> None:
    def code(line: str) -> object:
        message = answer(line)
        assert message is not None
        error = message["error"]
        assert isinstance(error, dict)
        return error["code"]  # pyright: ignore[reportUnknownVariableType]

    assert code("{not json") == RpcErrorCode.PARSE_ERROR
    assert code("[1]") == RpcErrorCode.INVALID_REQUEST
    assert code('{"id":1}') == RpcErrorCode.INVALID_REQUEST
    assert code('{"id":1,"method":"nope"}') == RpcErrorCode.METHOD_NOT_FOUND
    assert code('{"id":1,"method":"echo"}') == RpcErrorCode.INVALID_PARAMS
    assert code('{"id":1,"method":"refuse"}') == RpcErrorCode.NOT_FOUND
    assert code('{"id":1,"method":"crash"}') == RpcErrorCode.INTERNAL_ERROR


def test_an_engine_error_carries_its_data_and_an_unexpected_one_its_trace() -> None:
    refused = answer('{"id":"a","method":"refuse"}')
    crashed = answer('{"id":"b","method":"crash"}')

    assert refused == {
        "jsonrpc": "2.0",
        "id": "a",
        "error": {"code": -32001, "message": "Nothing matches card-gone.", "data": {"windows": {}}},
    }
    assert crashed is not None
    error = crashed["error"]
    assert isinstance(error, dict)
    assert error["message"] == "broken"
    assert "LookupError" in str(error["data"])  # pyright: ignore[reportUnknownArgumentType]


def test_the_announcement_names_the_protocol_pid_address_and_methods(tmp_path: Path) -> None:
    path = write_announcement(tmp_path, 1, "/tmp/c/app.sock", ["tray.menu", "hello", "click"])

    assert path == tmp_path / ANNOUNCEMENT
    assert json.loads(path.read_text(encoding="utf-8")) == {
        "protocol": 1,
        "pid": os.getpid(),
        "address": "/tmp/c/app.sock",
        "methods": ["click", "hello", "tray.menu"],
    }
    assert [item.name for item in tmp_path.iterdir()] == [ANNOUNCEMENT]
