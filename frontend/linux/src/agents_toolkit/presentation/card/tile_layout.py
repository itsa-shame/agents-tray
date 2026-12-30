"""The subscriptions' layout (UI/Components/Card/Helpers/TileLayout.cs).

In the chosen view (config `subscriptionView`), or by their number until one is chosen: up to ROW_MAX tiles, up to
TWO_ROWS_MAX icons, more the list. Tiles past ROW_MAX turn pages of ROW_MAX; icons past TWO_ROWS_MAX scroll sideways.
C#'s static `TileLayout.For` is `layout_for` here.
"""

from __future__ import annotations

from collections.abc import Sequence
from dataclasses import dataclass

from agents_toolkit.domain import agents
from agents_toolkit.domain.text import fold, trim
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.protocol.models import TileMode

ROW_MAX = 4
"""Tiles of 76 with gaps of 2 in the card's 316 wide tile area (380 less padding and the "+" column)."""

ICONS_PER_ROW = 8
"""Icons of 37 with gaps of 2 in the same area."""

TWO_ROWS_MAX = 2 * ICONS_PER_ROW


@dataclass(frozen=True, slots=True)
class TileLayout:
    """rows: how many tiles or icons each row holds, top to bottom; empty for the list."""

    mode: TileMode
    rows: tuple[int, ...]

    @property
    def scrolls(self) -> bool:
        """The icons are wider than the tile area, so they scroll sideways under a scroll bar (tiles turn pages)."""
        return self.mode == TileMode.TWO_ROWS and sum(self.rows) > TWO_ROWS_MAX

    @property
    def page_count(self) -> int:
        """Tiles: pages of ROW_MAX; icons and the list: one page."""
        total = sum(self.rows)
        return (total + ROW_MAX - 1) // ROW_MAX if self.mode == TileMode.ROW and total > ROW_MAX else 1

    def page_of(self, index: int) -> int:
        """The page the item at `index` is on."""
        return self.clamp_page(index // ROW_MAX) if self.mode == TileMode.ROW else 0

    def clamp_page(self, page: int) -> int:
        return min(max(page, 0), self.page_count - 1)

    def page_rows[T](self, items: Sequence[T], page: int) -> tuple[tuple[T, ...], ...]:
        """The rows `page` shows: tiles a row of that page's items, icons all their rows, the list none."""
        if self.mode == TileMode.ROW and self.rows:
            start = self.clamp_page(page) * ROW_MAX
            return (tuple(items[start : start + ROW_MAX]),)
        if self.mode == TileMode.TWO_ROWS:
            return self.split(items)
        return ()

    def split[T](self, items: Sequence[T]) -> tuple[tuple[T, ...], ...]:
        """The items cut into the rows, in order."""
        result: list[tuple[T, ...]] = []
        start = 0
        for length in self.rows:
            result.append(tuple(items[start : start + length]))
            start += length
        return tuple(result)


def default_view(count: int) -> TileMode:
    """The view while none is chosen: the one the number of subscriptions fits without scrolling."""
    if count <= ROW_MAX:
        return TileMode.ROW
    return TileMode.TWO_ROWS if count <= TWO_ROWS_MAX else TileMode.LIST


def layout_for(count: int, view: TileMode) -> TileLayout:
    if count <= 0:
        return TileLayout(view, ())
    match view:
        case TileMode.ROW:
            return TileLayout(TileMode.ROW, (count,))
        case TileMode.TWO_ROWS:
            return TileLayout(
                TileMode.TWO_ROWS, tuple(length for length in ((count + 1) // 2, count // 2) if length > 0)
            )
        case _:
            return TileLayout(TileMode.LIST, ())


def auto_switch(previous: int, count: int, view: TileMode) -> TileMode | None:
    """The view to switch to once, when the number just grew past a limit of the current one: tiles past ROW_MAX
    become icons, tiles or icons past TWO_ROWS_MAX the list. None otherwise, so a view chosen afterwards stays until a
    limit is crossed again."""
    if view == TileMode.LIST:
        return None
    if previous <= TWO_ROWS_MAX < count:
        return TileMode.LIST
    if view == TileMode.ROW and previous <= ROW_MAX < count:
        return TileMode.TWO_ROWS
    return None


def matches(row: AccountRow, query: str) -> bool:
    """The list's search: every word of the query in the subscription's name, agent or plan, case aside."""
    text = fold(" ".join((row.name, agents.display_name(row.agent), row.plan_name)))
    words = (trim(part) for part in query.split(" "))
    return all(fold(word) in text for word in words if word)
