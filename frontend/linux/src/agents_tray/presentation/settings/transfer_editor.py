"""The copy to another agent under the subscriptions table (docs/shared-memory/PLAN.md, T1 to T6; the Windows client's
Components/Settings/ViewModels/Editors/TransferEditor.cs, TransferKindChoice.cs).

The target, the kinds to tick (the instructions are not ticked at first), what the ticked kinds would write with what
the target agent will not honour of each, as the backend's preview listed it for every kind; then Copy, and what it did.
A tick filters the listed changes: the preview is asked once per target. Nothing is written before Copy.
"""

from __future__ import annotations

import logging
from collections.abc import Callable

from agents_tray.presentation.settings.editors import Confirm
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.vm_support import NotifyingModel, start
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import TransferChange, TransferKind, TransferReport

_log = logging.getLogger(__name__)

type ChangeLines = Callable[[TransferChange], tuple[str, ...]]


class TransferKindChoice(NotifyingModel):
    """One check box of the copy form: a kind of entry, ticked at first but for the instructions."""

    def __init__(self, kind: TransferKind, text: str, toggled: Callable[[], None]) -> None:
        super().__init__()
        self._kind = kind
        self._text = text
        self._is_checked = kind != TransferKind.INSTRUCTIONS
        self._toggled = toggled

    @property
    def kind(self) -> TransferKind:
        return self._kind

    @property
    def text(self) -> str:
        return self._text

    @property
    def is_checked(self) -> bool:
        return self._is_checked

    def toggle(self) -> None:
        self._set("is_checked", not self._is_checked)
        self._toggled()


class TransferEditor(NotifyingModel):
    def __init__(self, texts: Texts, apply: Confirm, cancel: Callable[[], None], choose: Callable[[str], None]) -> None:
        super().__init__()
        self._texts = texts
        self._apply = apply
        self._cancel = cancel
        self._choose = choose
        self._all: tuple[TransferChange, ...] = ()
        self._lines: ChangeLines = lambda _: ()
        self._loaded = False
        self._written = 0
        self._title = ""
        self._help = ""
        self._targets: tuple[SelectOption[str], ...] = ()
        self._selected_target: str | None = None
        self._kinds: tuple[TransferKindChoice, ...] = ()
        self._changes: tuple[str, ...] = ()
        self._error: str | None = None
        self._done = ""
        self._busy = False

    @property
    def title(self) -> str:
        return self._title

    @property
    def help(self) -> str:
        return self._help

    @property
    def targets(self) -> tuple[SelectOption[str], ...]:
        """The machine's subscriptions of other agents: the value is the subscription's key."""
        return self._targets

    @property
    def selected_target(self) -> str | None:
        """The chosen target's key; None before one is chosen."""
        return self._selected_target

    @property
    def kinds(self) -> tuple[TransferKindChoice, ...]:
        return self._kinds

    @property
    def changes(self) -> tuple[str, ...]:
        """ "added · skill review" and the notes under it: the ticked kinds' changes, or what the copy did."""
        return self._changes

    @property
    def changes_text(self) -> str:
        return "\n".join(self._changes)

    @property
    def has_changes(self) -> bool:
        return len(self._changes) > 0

    @property
    def show_nothing(self) -> bool:
        """The preview came, and the ticked kinds change nothing."""
        return self._loaded and not self.has_changes and not self._done

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def done(self) -> str:
        """What the copy did; "" before."""
        return self._done

    @property
    def has_done(self) -> bool:
        return len(self._done) > 0

    @property
    def busy(self) -> bool:
        return self._busy

    @busy.setter
    def busy(self, value: bool) -> None:
        if self._set("busy", value):
            self.changed("can_apply")

    @property
    def can_apply(self) -> bool:
        """The preview is there, something would be written, and it was not copied yet."""
        return self._loaded and self._written > 0 and not self._busy and not self.has_done

    @property
    def close_text(self) -> str:
        """Cancel before the copy, Close after it."""
        return self._texts.close if self.has_done else self._texts.cancel

    @property
    def chosen(self) -> tuple[TransferKind, ...]:
        return tuple(choice.kind for choice in self._kinds if choice.is_checked)

    def apply(self) -> None:
        if self.can_apply:
            start(self._apply(), _log, "copying to another agent")

    def cancel(self) -> None:
        self._cancel()

    def choose_target(self, key: str) -> None:
        self._choose(key)

    def open(self, texts: Texts, title: str, targets: tuple[SelectOption[str], ...]) -> None:
        """The form opens for a source: its targets, none chosen."""
        self._texts = texts
        self._set("selected_target", None)
        self._set("title", title)
        self._set("help", "")
        self._set("targets", targets)
        self._set("kinds", ())
        self._clear()

    def aim(self, target: str, help_text: str, kind_name: Callable[[TransferKind], str]) -> None:
        """A target was chosen: the help names it, the kinds are ticked afresh, the preview is awaited."""
        self._set("selected_target", target)
        self._set("help", help_text)
        self._set("kinds", tuple(TransferKindChoice(kind, kind_name(kind), self._filter) for kind in TransferKind))
        self._clear()

    def show(self, preview: TransferReport, lines: ChangeLines) -> None:
        """The backend's preview of every kind; the ticked ones show."""
        self._all = preview.changes
        self._lines = lines
        self._loaded = True
        self._filter()

    def fail(self, error: str) -> None:
        self._set_error(error)

    def finish(self, report: TransferReport) -> None:
        """The copy was made: what it wrote, and where what it replaced is."""
        self._set_error(None)
        self._set_changes(tuple(line for change in report.changes for line in self._lines(change)))
        written = sum(1 for change in report.changes if not change.skipped)
        t = self._texts
        self._set_done(
            t.format_with(t.transfer_done, written, report.backup_folder)
            if report.backup_folder is not None
            else t.format_with(t.transfer_done_no_backup, written)
        )

    def _clear(self) -> None:
        self._all = ()
        self._loaded = False
        self._written = 0
        self._set_error(None)
        self._set_done("")
        self._set_changes(())
        self.changed("show_nothing", "close_text", "can_apply")

    def _filter(self) -> None:
        kinds = set(self.chosen)
        shown = tuple(change for change in self._all if change.kind in kinds)
        self._written = sum(1 for change in shown if not change.skipped)
        self._set_changes(tuple(line for change in shown for line in self._lines(change)))
        self.changed("show_nothing", "can_apply")

    def _set_changes(self, changes: tuple[str, ...]) -> None:
        self._set("changes", changes)
        self.changed("changes_text", "has_changes", "show_nothing", "can_apply")

    def _set_error(self, error: str | None) -> None:
        if self._set("error", error):
            self.changed("has_error")

    def _set_done(self, done: str) -> None:
        if self._set("done", done):
            self.changed("has_done", "show_nothing", "close_text", "can_apply")
