"""What the commands ask of the toolkit and of the app (the parts of Services/Ui and Commands that touch MAUI).

`gtk/driver.py` implements UiDriver over GTK widgets and `gtk/hosting.py` AppPort over the controller; the commands
stay plain Python and their tests use fakes.
"""

from __future__ import annotations

import enum
from collections.abc import Sequence
from pathlib import Path
from typing import Protocol

from agents_toolkit.design.tray_icon_state import TrayIconState
from agents_toolkit.testengine.tree import UiTree


class SelectOutcome(enum.Enum):
    """What `select` did to a select.

    PICKED: the control took the value itself (no list of its own to journal).
    LISTED: the value was picked in the control's own list (a Gtk.DropDown's popover): journaled as a click on the
        option's row, `select-option:<value>`, as a person's second click.
    OPENED: an app-drawn list is open now: its option's row (`select-option:<value>`) is tapped next.
    """

    PICKED = "picked"
    LISTED = "listed"
    OPENED = "opened"


class UiDriver[N](Protocol):
    @property
    def tree(self) -> UiTree[N]: ...

    def window_infos(self) -> Sequence[dict[str, object]]:
        """`[{name, title, page, width, height}]` of the open windows."""
        ...

    def close_window(self, name: str) -> None:
        """Asks the window to close as its close button does."""
        ...

    async def next_turn(self) -> None:
        """Returns once the main loop has run what an action dispatched (idle callbacks queued before)."""
        ...

    def tap(self, node: N, button: str, taps: int) -> None:
        """A click (`primary` / `secondary`, one or two taps) the way the control's own handler takes it."""
        ...

    def hover(self, node: N, leave: bool) -> None:
        """The pointer over the nearest control at or above `node` that reacts to it (or away from it)."""
        ...

    def fill(self, node: N, text: str, submit: bool) -> None: ...

    def toggle(self, node: N, value: bool | None) -> bool:
        """Sets the on/off state (None: the other one); False when it already had it."""
        ...

    def select(self, node: N, value: str) -> SelectOutcome: ...

    def window_content(self, name: str) -> N:
        """What a screenshot of the window `name` captures."""
        ...

    async def capture(self, node: N, path: Path) -> Path:
        """Renders the control to a PNG at `path`."""
        ...


class AppPort(Protocol):
    """The app as a whole, as `hello`, `exit` and `tray.state` see it."""

    @property
    def started(self) -> bool:
        """The UI started (the controller exists)."""
        ...

    @property
    def loaded(self) -> bool:
        """The first refresh is applied: tiles, the agents in menus, New agent's subscription."""
        ...

    @property
    def version(self) -> str | None: ...

    def icon_state(self) -> TrayIconState | None: ...

    async def exit(self) -> bool:
        """Asks the app to quit as `agents-toolkit --exit` does; True when the message was delivered."""
        ...
