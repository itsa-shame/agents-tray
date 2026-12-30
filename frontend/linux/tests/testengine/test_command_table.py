from __future__ import annotations

import asyncio

import pytest

from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.rpc_params import EMPTY, RpcParams


async def hi(_params: RpcParams) -> object:
    return "hi"


def test_a_method_runs_its_handler_and_an_unknown_one_is_method_not_found() -> None:
    table = CommandTable().add("hello", hi)

    assert asyncio.run(_awaited(table.invoke("hello", EMPTY))) == "hi"
    assert table.methods == ("hello",)
    # Refused before any handler runs.
    with pytest.raises(EngineError) as error:
        table.invoke("nope", EMPTY)
    assert error.value.code == RpcErrorCode.METHOD_NOT_FOUND


def test_a_method_registered_twice_is_a_mistake() -> None:
    table = CommandTable().add("hello", hi)

    with pytest.raises(ValueError, match="twice"):
        table.add("hello", hi)


async def _awaited(work: object) -> object:
    assert asyncio.iscoroutine(work)
    return await work
