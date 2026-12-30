"""The tray icon's face and lamp for what the agents do, tick by tick (WinUI/Design/TrayAnimation.cs).

A waiting agent comes first: a surprised face under a pulsing lamp; a working one rolls the eyes once in two seconds;
otherwise nothing moves.
"""

from __future__ import annotations

import dataclasses
from typing import Final

from agents_toolkit.design.robot_face import RobotFace
from agents_toolkit.design.tray_icon_state import TrayIconState

TICK_MS: Final = 150

_WAITING_LAMP: Final = 0.2
_FINISHED_LAMP: Final = 0.18
_ROLL: Final = (
    *(RobotFace.EYES_DOWN,) * 7,
    RobotFace.EYES_LEFT,
    RobotFace.EYES_UP_LEFT,
    RobotFace.EYES_UP,
    RobotFace.EYES_UP_RIGHT,
    RobotFace.EYES_RIGHT,
    RobotFace.EYES_RIGHT,
)
_PULSE: Final = (0.165, 0.165, 0.18, 0.195, 0.21, 0.21, 0.21, 0.21, 0.195, 0.18, 0.165, 0.165)


def moves(state: TrayIconState) -> bool:
    """Whether the icon changes from tick to tick."""
    return state.waiting > 0 or state.working > 0


def at(state: TrayIconState, tick: int) -> TrayIconState:
    """The icon at a tick (0, 1, 2…)."""
    rolls = state.waiting == 0 and state.working > 0
    return dataclasses.replace(
        state,
        face=_ROLL[tick % len(_ROLL)] if rolls else _still_face(state),
        lamp=_PULSE[tick % len(_PULSE)] if state.waiting > 0 else _still_lamp(state),
    )


def still(state: TrayIconState) -> TrayIconState:
    """The icon without motion: idle agents, or a desktop with its animations turned off."""
    return dataclasses.replace(state, face=_still_face(state), lamp=_still_lamp(state))


def _still_face(state: TrayIconState) -> RobotFace:
    if state.sessions == 0:
        return RobotFace.MARK
    if state.waiting > 0:
        return RobotFace.SURPRISED
    return RobotFace.EYES_DOWN if state.working > 0 else RobotFace.NEUTRAL


def _still_lamp(state: TrayIconState) -> float:
    if state.waiting > 0:
        return _WAITING_LAMP
    return _FINISHED_LAMP if state.finished > 0 else 0
