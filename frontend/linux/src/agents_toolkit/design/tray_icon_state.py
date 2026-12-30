"""What the tray icon shows: the robot head and, with sessions running, a count badge (UI/Design/TrayIconState.cs)."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.design.rgba import Rgba


@dataclass(frozen=True, slots=True)
class TrayIconState:
    """`size` pixels per side; `light_panel`: the panel is light, so the mark is dark; `template`: macOS menu-bar
    template, only alpha counts; `mark`: the mark's own colour (a window's title-bar icon), None = panel contrast."""

    size: int
    sessions: int
    working: int
    light_panel: bool
    accent: Rgba
    template: bool = False
    mark: Rgba | None = None

    def __post_init__(self) -> None:
        if self.size <= 0:
            raise ValueError(f"TrayIconState.size must be positive, got {self.size}")
