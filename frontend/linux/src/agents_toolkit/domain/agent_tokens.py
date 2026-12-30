"""The user's tokens for the tray's MCP server (Domain/Config/Tokens/AgentTokens.cs, Domain/Config/AgentSessions.cs;
docs/mcp-tokens/PLAN.md): AppConfig.agent_tokens as a tuple, in the order they were made.

A subscription has one of them or none, since its settings hold one entry. A token's text is the backend's: a client
asks for it only to copy it (settings.agentToken).
"""

from __future__ import annotations

import dataclasses
import uuid
from collections.abc import Sequence

from agents_toolkit.domain.text import equals_ignore_case
from agents_toolkit.protocol.models import AgentSessions, AgentToken

MAX_NAME_LENGTH = 32


def new_id() -> str:
    """Made with the token and never used again, so a deleted token's text cannot come back."""
    return uuid.uuid4().hex


def normalized(allowed: AgentSessions) -> AgentSessions:
    """Without a right that says nothing: who may not open a session cannot send its prompt."""
    return dataclasses.replace(allowed, send=False) if allowed.send and not allowed.open else allowed


def allows_any(allowed: AgentSessions) -> bool:
    return allowed.open or allowed.headless


def find(tokens: Sequence[AgentToken], token_id: str | None) -> AgentToken | None:
    return next((token for token in tokens if token.id == token_id), None)


def for_subscription(tokens: Sequence[AgentToken], account_id: str) -> AgentToken | None:
    """The token a subscription's settings hold; None when it was given none."""
    return next((token for token in tokens if account_id in token.subscriptions), None)


def with_token(tokens: Sequence[AgentToken], token: AgentToken) -> tuple[AgentToken, ...]:
    """With the token, new or changed; the subscriptions it names are taken from the others."""
    others = tuple(
        token
        if item.id == token.id
        else dataclasses.replace(
            item, subscriptions=tuple(own for own in item.subscriptions if own not in token.subscriptions)
        )
        for item in tokens
    )
    return others if find(tokens, token.id) is not None else (*others, token)


def without(tokens: Sequence[AgentToken], token_id: str) -> tuple[AgentToken, ...]:
    return tuple(token for token in tokens if token.id != token_id)


def is_taken(tokens: Sequence[AgentToken], token_id: str, name: str) -> bool:
    """Whether a token other than `token_id` has the name."""
    return any(token.id != token_id and equals_ignore_case(token.name, name.strip()) for token in tokens)


def equals(first: Sequence[AgentToken], second: Sequence[AgentToken]) -> bool:
    """By value, the subscriptions' order aside."""
    return [_value(token) for token in first] == [_value(token) for token in second]


def _value(token: AgentToken) -> tuple[str, str, AgentSessions, bool, frozenset[str]]:
    return token.id, token.name, token.allowed, token.skill, frozenset(token.subscriptions)
