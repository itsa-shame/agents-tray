"""The engine's methods by name; a handler's result is the JSON-RPC result (Channel/CommandTable.cs)."""

from __future__ import annotations

from collections.abc import Awaitable, Callable

from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.rpc_params import RpcParams

type Handler = Callable[[RpcParams], Awaitable[object]]


class CommandTable:
    def __init__(self) -> None:
        self._handlers: dict[str, Handler] = {}

    @property
    def methods(self) -> tuple[str, ...]:
        return tuple(self._handlers)

    def add(self, method: str, handler: Handler) -> CommandTable:
        if method in self._handlers:
            raise ValueError(f"The method '{method}' is registered twice.")
        self._handlers[method] = handler
        return self

    def invoke(self, method: str, params: RpcParams) -> Awaitable[object]:
        """The handler's work; an unknown method is refused here, before any handler runs."""
        handler = self._handlers.get(method)
        if handler is None:
            raise EngineError(RpcErrorCode.METHOD_NOT_FOUND, f"No method '{method}'.")
        return handler(params)
