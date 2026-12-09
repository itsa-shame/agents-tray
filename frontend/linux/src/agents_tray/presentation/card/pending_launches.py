"""The launches the card waits on until their agent opened (`launch.settled`): "New agent" looks busy while any is
pending (UI/Components/Card/Helpers/PendingLaunches.cs).

A settlement can come before the launch's own answer (the runner attached first): its id is kept, and that launch is
not waited on. Both go after MAX_AGE (a lost notification, a restarted backend). A value: each change returns a new one.
"""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass
from datetime import datetime, timedelta
from types import MappingProxyType

MAX_AGE = timedelta(minutes=4)
"""Longer than the backend's longest wait (an IDE's 3½ minutes)."""

_EMPTY: Mapping[str, datetime] = MappingProxyType({})


@dataclass(frozen=True, slots=True)
class PendingLaunches:
    """`pending`: the launches answered as started and not settled yet, by id, with when they started;
    `settled_first`: the launches settled before their answer came, with when they settled."""

    pending: Mapping[str, datetime] = _EMPTY
    settled_first: Mapping[str, datetime] = _EMPTY

    @property
    def is_busy(self) -> bool:
        return len(self.pending) > 0

    def started(self, launch_id: str, now: datetime) -> PendingLaunches:
        """A launch answered as started: waited on, unless it settled already."""
        fresh = self.fresh(now)
        if launch_id in fresh.settled_first:
            return PendingLaunches(fresh.pending, _without(fresh.settled_first, launch_id))
        return PendingLaunches(_with(fresh.pending, launch_id, now), fresh.settled_first)

    def settled(self, launch_id: str, now: datetime) -> PendingLaunches:
        """A launch came out: no longer waited on; one not seen yet is remembered for its answer."""
        fresh = self.fresh(now)
        if launch_id in fresh.pending:
            return PendingLaunches(_without(fresh.pending, launch_id), fresh.settled_first)
        return PendingLaunches(fresh.pending, _with(fresh.settled_first, launch_id, now))

    def fresh(self, now: datetime) -> PendingLaunches:
        """Without the launches older than MAX_AGE."""
        return PendingLaunches(_young(self.pending, now), _young(self.settled_first, now))


NONE = PendingLaunches()
"""Nothing waited on."""


def _with(since: Mapping[str, datetime], launch_id: str, now: datetime) -> Mapping[str, datetime]:
    return MappingProxyType({**since, launch_id: now})


def _without(since: Mapping[str, datetime], launch_id: str) -> Mapping[str, datetime]:
    return MappingProxyType({key: at for key, at in since.items() if key != launch_id})


def _young(since: Mapping[str, datetime], now: datetime) -> Mapping[str, datetime]:
    if all(now - at < MAX_AGE for at in since.values()):
        return since
    return MappingProxyType({key: at for key, at in since.items() if now - at < MAX_AGE})
