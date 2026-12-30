"""What a server may have of this computer's (docs/protocol/types.md; docs/server-access/PLAN.md)."""

from __future__ import annotations

from dataclasses import dataclass

from .._wire import BOOL, INT, STR, Field, list_of, obj, register


@dataclass(frozen=True, slots=True, kw_only=True)
class OfferedServer:
    """An MCP server a server could have; `has_secrets`: it holds a key, whose value is never told."""

    name: str
    has_secrets: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class ServerAccessAnswer:
    """What the user lets a server have for one launch."""

    servers: tuple[str, ...]
    guides: bool
    memory: bool
    agent_sessions: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class ServerAccessOffer:
    """What a server could have; `last` is the answer to its last question."""

    machine_id: str
    servers: tuple[OfferedServer, ...]
    guides: int
    memory: bool
    agent_sessions: bool
    last: ServerAccessAnswer


register(
    OfferedServer,
    (
        Field("name", "name", STR),
        Field("has_secrets", "hasSecrets", BOOL),
    ),
)


register(
    ServerAccessAnswer,
    (
        Field("servers", "servers", list_of(STR)),
        Field("guides", "guides", BOOL),
        Field("memory", "memory", BOOL),
        Field("agent_sessions", "agentSessions", BOOL),
    ),
)


register(
    ServerAccessOffer,
    (
        Field("machine_id", "machineId", STR),
        Field("servers", "servers", list_of(obj(OfferedServer))),
        Field("guides", "guides", INT),
        Field("memory", "memory", BOOL),
        Field("agent_sessions", "agentSessions", BOOL),
        Field("last", "last", obj(ServerAccessAnswer)),
    ),
)
