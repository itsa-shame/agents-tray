"""The sessions whose turn ended since the user last looked at the card: the tray icon's green lamp
(WinUI/Common/Shell/FinishedTurns.cs)."""

from __future__ import annotations

from collections.abc import Sequence
from dataclasses import dataclass

from agents_toolkit.protocol.models import ActiveSession, SessionStatus

type _Key = tuple[str | None, int]


@dataclass(frozen=True, slots=True)
class FinishedTurns:
    """Fed with every scan; the next turn of the session, its end or the opened card takes it off."""

    finished: frozenset[_Key] = frozenset()
    working: frozenset[_Key] = frozenset()

    @property
    def count(self) -> int:
        return len(self.finished)

    def next(self, sessions: Sequence[ActiveSession], seen: bool) -> FinishedTurns:
        """`seen`: the card is open, so whatever ended, the user sees it."""
        working = _keys(sessions, SessionStatus.BUSY)
        if seen:
            return FinishedTurns(working=working)
        return FinishedTurns((self.finished | self.working) & _keys(sessions, SessionStatus.IDLE), working)


def _keys(sessions: Sequence[ActiveSession], status: SessionStatus) -> frozenset[_Key]:
    return frozenset((session.machine_id, session.pid) for session in sessions if session.status == status)
