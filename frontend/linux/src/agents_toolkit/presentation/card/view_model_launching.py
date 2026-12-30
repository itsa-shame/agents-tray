""" "New agent" while an agent is on its way: busy from the launch's answer until `launch.settled`
(UI/Components/Card/ViewModels/CardViewModel.Launching.cs).

The controller feeds it: launch_started(id, now) from the actions' answer, launch_settled(id, now) from the backend's
notification, expire_launches(now) once a launch's MAX_AGE is over, reset_launches() when the backend was connected
again (the launches of the one that went are gone with it).
"""

from __future__ import annotations

from collections.abc import Sequence
from datetime import datetime

from agents_toolkit.presentation.card import pending_launches
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.card.pending_launches import PendingLaunches
from agents_toolkit.presentation.card.view_model_state import CardState


class LaunchingMixin(CardState):
    _launches: PendingLaunches = pending_launches.NONE

    @property
    def is_launching(self) -> bool:
        """A launch has not opened its agent yet (an IDE can take a while): "New agent" shows a spinner."""
        return self._launches.is_busy

    @property
    def new_agent_button_tip(self) -> str:
        """ "New agent"'s tooltip: what it starts, or that an agent is opening."""
        return self._t.new_agent_opening if self.is_launching else self._new_agent_tip

    def cancel_launches(self) -> None:
        """The ✕ beside "New agent": gives up every launch the card waits on. The card stops waiting now; the backend
        stops the server's wait for a folder's first copy (and that unfinished copy's mapping) or a terminal that has
        not run its agent yet."""
        ids = list(self._launches.pending)
        if not ids:
            return
        self._forget_launch_wait()
        self._show_launches(PendingLaunches(settled_first=self._launches.settled_first))
        self._show_accounts([item.row for item in self._accounts])
        self._actions.cancel_launches(ids)

    def _forget_launch_wait(self) -> None:
        """The server's launch the card waited on is given up (view_model_machines)."""

    def _show_accounts(self, rows: Sequence[AccountRow]) -> None:
        """The tiles drawn again (view_model_tiles)."""
        raise NotImplementedError

    def launch_started(self, launch_id: str, now: datetime) -> None:
        self._show_launches(self._launches.started(launch_id, now))

    def launch_settled(self, launch_id: str, now: datetime) -> None:
        """A launch settled, or a server's launch call returned: "New agent" and the first copy's bar let it go."""
        self._show_launches(self._launches.settled(launch_id, now))
        self._clear_launch_wait(launch_id)

    def _clear_launch_wait(self, launch_id: str) -> None:
        """A server's launch the card waited on returned (view_model_machines)."""

    def expire_launches(self, now: datetime) -> None:
        """Lets go of launches the backend never settled (pending_launches.MAX_AGE)."""
        self._show_launches(self._launches.fresh(now))

    def reset_launches(self) -> None:
        """The backend was connected again: nothing it was waiting on will settle."""
        self._show_launches(pending_launches.NONE)

    def _show_launches(self, launches: PendingLaunches) -> None:
        was = self.is_launching
        self._launches = launches
        if was != self.is_launching:
            self.changed("is_launching", "new_agent_button_tip")
