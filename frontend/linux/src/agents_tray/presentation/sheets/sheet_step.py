"""A step in a sheet's path (docs/settings-sheets/PLAN.md; the Windows client's Common/Sheets/SheetStep.cs): its place
and name, the current one strong, those behind ticked. A sheet whose steps can be visited in any order lets each be
clicked (`can_go`); otherwise Back and Next walk the path."""

from __future__ import annotations

from collections.abc import Sequence
from dataclasses import dataclass


@dataclass(frozen=True, slots=True)
class SheetStep:
    key: str
    position: int
    name: str
    is_current: bool
    is_done: bool
    can_go: bool = False

    @property
    def id(self) -> str:
        """`sheet-step:Choose` (docs/testing/harness/ui-ids.md)."""
        return "sheet-step:" + self.key

    @property
    def number(self) -> str:
        return str(self.position)

    @property
    def is_ahead(self) -> bool:
        return not self.is_current and not self.is_done


def path(steps: Sequence[tuple[str, str]], at: int, can_go: bool = False) -> tuple[SheetStep, ...]:
    """The steps (key, name) in order, the one at `at` current, those before it done."""
    return tuple(
        SheetStep(key, index + 1, name, index == at, index < at, can_go) for index, (key, name) in enumerate(steps)
    )
