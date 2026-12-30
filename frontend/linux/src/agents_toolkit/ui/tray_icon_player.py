"""Shows the tray icon and plays its motion (WinUI/Common/Shell/TrayIconPlayer.cs, design/tray_animation.py).

A timer runs only while the icon moves, and a tick that changes nothing sends nothing to the panel. A frame is drawn
once: the pure Python raster is slow beside a tick, and the motion repeats a few frames.
"""

from __future__ import annotations

from collections.abc import Callable
from functools import lru_cache

from gi.repository import GLib

from agents_toolkit.design import tray_animation, tray_icon_raster
from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.design.tray_icon_state import TrayIconState

_FRAMES_KEPT = 64

_frame = lru_cache(maxsize=_FRAMES_KEPT)(tray_icon_raster.render)


class TrayIconPlayer:
    def __init__(self, update: Callable[[IconBitmap, str], None]) -> None:
        """update: hands the panel an icon and its tooltip (LinuxShell.update_tray)."""
        self._update = update
        self._facts: TrayIconState | None = None
        self._tooltip = ""
        self._tick = 0
        self._timer = 0
        self.shown: TrayIconState | None = None
        """The icon in the panel now; None before the first one."""

    def show(self, facts: TrayIconState, tooltip: str, motion: bool, force: bool) -> None:
        """`facts`: the counts and the panel's look (the face and the lamp are the player's); `motion` False: the
        desktop's animations are off; `force`: send the icon even if it is the one shown."""
        moves = motion and tray_animation.moves(facts)
        if not force and facts == self._facts and tooltip == self._tooltip and moves == (self._timer != 0):
            return
        force = force or tooltip != self._tooltip
        self._facts = facts
        self._tooltip = tooltip
        if moves and not self._timer:
            self._tick = 0
            self._timer = GLib.timeout_add(tray_animation.TICK_MS, self._next)
        elif not moves:
            self.stop()
        self._draw(force)

    def stop(self) -> None:
        if self._timer:
            GLib.source_remove(self._timer)
            self._timer = 0

    def _next(self) -> bool:
        self._tick += 1
        self._draw(force=False)
        return GLib.SOURCE_CONTINUE

    def _draw(self, force: bool) -> None:
        facts = self._facts
        if facts is None:
            return
        state = tray_animation.at(facts, self._tick) if self._timer else tray_animation.still(facts)
        if not force and state == self.shown:
            return
        self._update(_frame(state), self._tooltip)
        self.shown = state
