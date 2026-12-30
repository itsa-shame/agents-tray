"""What the tray icon shows: the robot head and, with sessions running, a count badge (UI/Design/TrayIconState.cs)."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.robot_face import RobotFace


@dataclass(frozen=True, slots=True)
class TrayIconState:
    """`size` pixels per side; `light_panel`: the panel is light, so the mark is dark; `template`: macOS menu-bar
    template, only alpha counts; `mark`: the mark's own colour (a window's title-bar icon), None = panel contrast;
    `waiting`: the sessions that wait for the user's answer; `finished`: those whose turn ended since the user last
    looked. `face` and `lamp` follow from the counts and the tick (tray_animation sets them); `lamp`: the radius of the
    lamp on the left antenna in shares of the icon's side, 0 = none, yellow for a waiting session, else green."""

    size: int
    sessions: int
    working: int
    light_panel: bool
    accent: Rgba
    template: bool = False
    mark: Rgba | None = None
    waiting: int = 0
    finished: int = 0
    face: RobotFace = RobotFace.MARK
    lamp: float = 0

    def __post_init__(self) -> None:
        if self.size <= 0:
            raise ValueError(f"TrayIconState.size must be positive, got {self.size}")
