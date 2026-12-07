"""One command of SVG path data with its numbers, arc flags as 0 or 1 (UI/Design/PathSegment.cs)."""

from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True, slots=True)
class PathSegment:
    command: str
    args: tuple[float, ...]
