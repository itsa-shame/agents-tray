"""The card's scans, one at a time (the Windows client's TrayController.RefreshAsync guard), and when a server's
connection asks for one (docs/remote-agents/ui.md).

A scan asked for because something changed (`state.changed`, a server just connected, the card shown) is never lost: one
asked for while a scan runs makes one more scan right after it, since the running one may have been answered before
the change. The backend raises `state.changed` when a server's scan answer brings news (its first answer on a link,
other agents installed or signed in, another plan: docs/protocol/README.md), and that answer can reach it while the
client's own scan, which started the server's read, is still on its way. The timer's scan is dropped while one runs:
the next tick comes anyway.
"""

from __future__ import annotations

from collections.abc import Awaitable, Callable, Sequence

from agents_toolkit.protocol.models import Machine


class CardScans:
    def __init__(self, scan: Callable[[], Awaitable[None]]) -> None:
        """scan: one scan and its display; it handles the backend's errors itself."""
        self._scan = scan
        self._running = False
        self._again = False

    @property
    def running(self) -> bool:
        return self._running

    async def request(self) -> None:
        """A scan for a change: now, or right after the one that runs (several requests meanwhile make one scan)."""
        if self._running:
            self._again = True
            return
        await self._run()

    async def tick(self) -> None:
        """The timer's scan: none while one runs."""
        if not self._running:
            await self._run()

    async def _run(self) -> None:
        self._running = True
        try:
            while True:
                self._again = False
                await self._scan()
                if not self._again:
                    return
        finally:
            self._running = False
            self._again = False


def connected_ids(machines: Sequence[Machine]) -> frozenset[str]:
    """The servers whose data is in the answers now."""
    return frozenset(m.id for m in machines if m.connection is not None and m.connection.is_connected)


def newly_connected(before: frozenset[str], machines: Sequence[Machine]) -> bool:
    """A server connected since `before`: a scan now starts the backend's read of it (its answer comes back with
    `state.changed`), rather than the timer's next scan."""
    return bool(connected_ids(machines) - before)
