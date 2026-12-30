"""Recent with pinned sessions (UI/Components/Card/Helpers/RecentList.cs).

The pins first, in pin order (the fresh data of a pin that is among the newest sessions, else what the pin remembers; a
pin that runs now is left out while it runs), then the newest other sessions in the places left, so pins do not make
the list longer unless there are more of them than places. A session is its machine's: a server's session id matches
that server's pins only.
"""

from __future__ import annotations

from collections.abc import Sequence, Set

from agents_toolkit.domain import pinned as pin_rules
from agents_toolkit.domain.sessions import recent_from
from agents_toolkit.presentation.card.models import RecentEntry
from agents_toolkit.protocol.models import PinnedSession, RecentSession


def compose(
    recent: Sequence[RecentSession],
    pins: tuple[PinnedSession, ...],
    running_ids: Set[str],
    count: int,
) -> tuple[RecentEntry, ...]:
    pinned = [
        RecentEntry(
            next(
                (session for session in recent if pin_rules.is_pin_of(pin, session.session_id, session.machine_id)),
                recent_from(pin),
            ),
            True,
        )
        for pin in pins
        if pin.id not in running_ids
    ]
    others = [
        RecentEntry(session, False)
        for session in recent
        if not pin_rules.contains(pins, session.session_id, session.machine_id)
    ]
    return (*pinned, *others[: max(0, count - len(pinned))])
