"""The session search's row items (UI/Components/History/ViewModels/PagerItem.cs, RecentItem.cs, SearchTabItem.cs).

As on the card (card.items), a command is a callable the view calls with the parameter the XAML bound: `item.go(item
.page)`, `tab.select(tab.folder)`, `tab.menu(tab.folder)` (a right click), `item.commands.resume(item.row)`,
`item.commands.toggle_pin(item.row)`.
"""

from __future__ import annotations

from collections.abc import Callable
from dataclasses import KW_ONLY, dataclass, field

from agents_toolkit.presentation.card.items import RowCommands
from agents_toolkit.presentation.card.models import RecentRow
from agents_toolkit.presentation.texts import Texts


@dataclass(frozen=True, slots=True)
class PagerItem:
    """A page number under the history's results (or a gap, "…"); the current one in the accent."""

    page: int
    label: str
    is_current: bool
    is_gap: bool
    go: Callable[[int], None] = field(compare=False)

    @property
    def is_page(self) -> bool:
        return not self.is_gap


@dataclass(frozen=True, slots=True)
class RecentItem:
    """A finished session's row, in the card's Recent and in the history.

    in_history: a row of the session history: a click on it resumes the session, so it has no resume button.
    """

    row: RecentRow
    commands: RowCommands
    t: Texts
    _: KW_ONLY
    in_history: bool = False

    @property
    def show_resume_button(self) -> bool:
        return not self.in_history

    @property
    def pin_tip(self) -> str:
        """The pin button's tooltip: pin, or unpin a pinned session."""
        return self.t.unpin_session if self.row.is_pinned else self.t.pin_session


@dataclass(frozen=True, slots=True)
class SearchTabItem:
    """A tab of the session search: every folder (`folder` None) or one project folder; a pinned one shows a pin."""

    folder: str | None
    label: str
    count_text: str
    is_selected: bool
    is_pinned: bool
    select: Callable[[str | None], None] = field(compare=False)
    menu: Callable[[str | None], None] = field(compare=False)
