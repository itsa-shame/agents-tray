"""A sheet over the settings window (docs/settings-sheets/PLAN.md, decision 1; the Windows client's
Common/Sheets/SheetViewModel.cs): a title, the path of its steps, the step's page (a view of its own) and the buttons:
Back on the left, the step's action and Cancel / Close on the right. Esc and Cancel close it the same way: the sheet
takes back what it drafted, then the window drops it.

A subclass says what each part shows and calls `raise_frame()` when its state moves on; the frame watches the name
"frame". `closed` fires once, after the sheet's own clean-up."""

from __future__ import annotations

from agents_toolkit.events import Signal
from agents_toolkit.presentation.observable import Observable
from agents_toolkit.presentation.sheets.sheet_step import SheetStep
from agents_toolkit.presentation.texts import Texts

FRAME = "frame"


class SheetViewModel(Observable):
    def __init__(self, texts: Texts) -> None:
        super().__init__()
        self._texts = texts
        self._closed = False
        self.closed = Signal()

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def id(self) -> str:
        """The sheet's name in ids: the card is `<id>-sheet` (docs/testing/harness/ui-ids.md)."""
        raise NotImplementedError

    @property
    def card_id(self) -> str:
        return self.id + "-sheet"

    @property
    def title(self) -> str:
        raise NotImplementedError

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        """The path across the top; empty for a sheet of one page."""
        return ()

    @property
    def has_steps(self) -> bool:
        return len(self.steps) > 0

    @property
    def can_go_back(self) -> bool:
        return False

    @property
    def primary_text(self) -> str | None:
        """The step's action ("Next", "Import", "Sync"); None hides the button."""
        return None

    @property
    def primary_id(self) -> str:
        """`sheet-next`, or the id of the page button the action replaces (decision 3)."""
        return "sheet-next"

    @property
    def can_primary(self) -> bool:
        return True

    @property
    def close_text(self) -> str:
        """Cancel before the sheet did anything, Close after."""
        return self._texts.cancel

    @property
    def busy_text(self) -> str | None:
        """What is on its way, in words; None at rest."""
        return None

    @property
    def is_closed(self) -> bool:
        return self._closed

    def back(self) -> None:
        if self.can_go_back:
            self._back()

    def primary(self) -> None:
        if self.primary_text is not None and self.can_primary:
            self._primary()

    def go(self, key: str) -> None:
        """A click on a step that can be gone to."""

    def close(self) -> None:
        """Cancel, Close or Esc: the sheet's own clean-up, then the window drops it. Only the first call counts."""
        if self._closed:
            return
        self._closed = True
        self._on_closing()
        self.closed.emit()

    def show_texts(self, texts: Texts) -> None:
        self._texts = texts
        self._on_texts()
        self.raise_frame()

    def raise_frame(self) -> None:
        """Every part of the frame again: the title, the path, the buttons, the busy line."""
        self.changed(FRAME)

    def _back(self) -> None:
        pass

    def _primary(self) -> None:
        pass

    def _on_closing(self) -> None:
        """Before the window drops the sheet: Cancel takes back what it drafted."""

    def _on_texts(self) -> None:
        """The language changed: what the subclass worded itself."""
