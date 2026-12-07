"""JSON-RPC 2.0's error codes and the engine's own, and the error that carries one to the client
(Services/Models/RpcErrorCodes.cs, EngineException.cs)."""

from __future__ import annotations

import enum


class RpcErrorCode(enum.IntEnum):
    PARSE_ERROR = -32700
    INVALID_REQUEST = -32600
    METHOD_NOT_FOUND = -32601
    INVALID_PARAMS = -32602
    INTERNAL_ERROR = -32603
    NOT_FOUND = -32001
    """No control matches the locator."""
    AMBIGUOUS = -32002
    """More than one control matches the locator."""
    NOT_ACTIONABLE = -32003
    """The control is disabled or hidden, or cannot take this action."""
    TIMEOUT = -32004
    """A wait ran out of time."""
    WRONG_STATE = -32005
    """The app is not in a state for this order (not started yet, no menu shown, no dialog open)."""


class EngineError(Exception):
    """An order the engine cannot carry out, answered as a JSON-RPC error with `code` and `data` (for a locator that
    found nothing: the windows' trees)."""

    def __init__(self, code: RpcErrorCode, message: str, data: object | None = None) -> None:
        super().__init__(message)
        self.code = code
        self.message = message
        self.data = data


def bad_params(message: str) -> EngineError:
    return EngineError(RpcErrorCode.INVALID_PARAMS, message)
