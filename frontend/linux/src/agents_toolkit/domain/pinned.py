"""The sessions pinned to the top of Recent, the latest pin first (Domain/Config/PinnedSessions.cs).

config `pinnedSessions` is a `tuple[PinnedSession, ...]`; a pin keeps what showing and resuming a session needs once
it is no longer among the newest ones, its machine too: a session is named by its machine and its id, so a pin of this
computer's session and one of a server's with the same id are two pins.
"""

from __future__ import annotations

from collections.abc import Iterable

from agents_toolkit.domain.subscription_keys import same_machine
from agents_toolkit.protocol.models import PinnedSession, is_local_machine

MAX_PINS = 20
"""Pinning more drops the oldest pin."""

MAX_TITLE_LENGTH = 200
"""PinnedSession.MaxTitleLength."""

NONE: tuple[PinnedSession, ...] = ()


def key_of(pin: PinnedSession) -> str:
    """PinnedSession.Key: the session id, after the machine's id and a slash for a server's."""
    return pin.id if is_local_machine(pin.machine_id) else f"{pin.machine_id}/{pin.id}"


def is_pin_of(pin: PinnedSession, session_id: str, machine_id: str | None = None) -> bool:
    """PinnedSession.Is: whether this pins the session `session_id` of `machine_id` (None = this computer)."""
    return pin.id == session_id and same_machine(pin.machine_id, machine_id)


def create(items: Iterable[PinnedSession]) -> tuple[PinnedSession, ...]:
    """The C# constructor: each session (machine and id) once, the first wins, at most MAX_PINS."""
    seen: set[str] = set()
    kept: list[PinnedSession] = []
    for item in items:
        key = key_of(item)
        if key not in seen:
            seen.add(key)
            kept.append(item)
    return tuple(kept[:MAX_PINS])


def is_empty(pins: tuple[PinnedSession, ...]) -> bool:
    return len(pins) == 0


def contains(pins: tuple[PinnedSession, ...], session_id: str, machine_id: str | None = None) -> bool:
    """Whether the session `session_id` of `machine_id` (None = this computer) is pinned."""
    return any(is_pin_of(item, session_id, machine_id) for item in pins)


def pin(pins: tuple[PinnedSession, ...], session: PinnedSession) -> tuple[PinnedSession, ...]:
    """First (pinned again: moved up)."""
    return create([session, *(item for item in pins if not is_pin_of(item, session.id, session.machine_id))])


def unpin(pins: tuple[PinnedSession, ...], session_id: str, machine_id: str | None = None) -> tuple[PinnedSession, ...]:
    return create(item for item in pins if not is_pin_of(item, session_id, machine_id))
