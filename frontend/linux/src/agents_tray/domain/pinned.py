"""The sessions pinned to the top of Recent, the latest pin first (Domain/Config/PinnedSessions.cs).

config `pinnedSessions` is a `tuple[PinnedSession, ...]`; a pin keeps what showing and resuming a session needs once
it is no longer among the newest ones.
"""

from __future__ import annotations

from collections.abc import Iterable

from agents_tray.protocol.models import PinnedSession

MAX_PINS = 20
"""Pinning more drops the oldest pin."""

MAX_TITLE_LENGTH = 200
"""PinnedSession.MaxTitleLength."""

NONE: tuple[PinnedSession, ...] = ()


def create(items: Iterable[PinnedSession]) -> tuple[PinnedSession, ...]:
    """The C# constructor: each session id once (the first wins), at most MAX_PINS."""
    seen: set[str] = set()
    kept: list[PinnedSession] = []
    for item in items:
        if item.id not in seen:
            seen.add(item.id)
            kept.append(item)
    return tuple(kept[:MAX_PINS])


def is_empty(pins: tuple[PinnedSession, ...]) -> bool:
    return len(pins) == 0


def contains(pins: tuple[PinnedSession, ...], session_id: str) -> bool:
    return any(item.id == session_id for item in pins)


def pin(pins: tuple[PinnedSession, ...], session: PinnedSession) -> tuple[PinnedSession, ...]:
    """First (pinned again: moved up)."""
    return create([session, *(item for item in pins if item.id != session.id)])


def unpin(pins: tuple[PinnedSession, ...], session_id: str) -> tuple[PinnedSession, ...]:
    return create(item for item in pins if item.id != session_id)
