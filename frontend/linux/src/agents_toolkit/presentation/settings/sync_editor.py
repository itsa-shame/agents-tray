"""The sync with the master under the agents table (UI/Components/Settings/ViewModels/Editors/SyncEditor.cs).

Which way (the title), what it does (the help), the items to tick (skills and rules at first) and the changes the
ticked ones make, as the backend's preview listed them for every item; then Sync, and what it did. A tick filters the
listed changes: the preview is asked once.
"""

from __future__ import annotations

import logging
from collections.abc import Callable

from agents_toolkit.presentation.settings.editors import Confirm, SeedChoice
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import SeedItem, SyncChange, SyncChangeKind, SyncReport

_log = logging.getLogger(__name__)


class SyncEditor(NotifyingModel):
    def __init__(self, texts: Texts, apply: Confirm, cancel: Callable[[], None]) -> None:
        super().__init__()
        self._texts = texts
        self._apply = apply
        self._cancel = cancel
        self._all: tuple[SyncChange, ...] = ()
        self._loaded = False
        self._title = ""
        self._help = ""
        self._choices: tuple[SeedChoice, ...] = ()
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
    def choices(self) -> tuple[SeedChoice, ...]:
        """The agent's items: what is ticked is compared and copied."""
        return self._choices

    @property
    def changes(self) -> tuple[str, ...]:
        """ "replaced · rules/sql.md": the changes of the ticked items, or what the sync did."""
        return self._changes

    @property
    def changes_text(self) -> str:
        """The changes one to a line, as the form shows them."""
        return "\n".join(self._changes)

    @property
    def has_changes(self) -> bool:
        return len(self._changes) > 0

    @property
    def show_nothing(self) -> bool:
        """The preview came, and the ticked items change nothing."""
        return self._loaded and not self.has_changes and not self._done

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def done(self) -> str:
        """What the sync did; "" before."""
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
        """The preview is there, something would change, and it was not synced yet."""
        return self._loaded and self.has_changes and not self._busy and not self.has_done

    @property
    def close_text(self) -> str:
        """Cancel before the sync, Close after it."""
        return self._texts.close if self.has_done else self._texts.cancel

    @property
    def chosen(self) -> tuple[SeedItem, ...]:
        """The ticked items, in the agent's order."""
        return tuple(choice.item for choice in self._choices if choice.is_checked)

    def apply(self) -> None:
        if self.can_apply:
            start(self._apply(), _log, "syncing with the master")

    def cancel(self) -> None:
        self._cancel()

    def open(self, texts: Texts, title: str, help_text: str) -> None:
        """A new sync: its title and help, nothing listed yet."""
        self._texts = texts
        self._loaded = False
        self._all = ()
        self._set("title", title)
        self._set("help", help_text)
        self._set_error(None)
        self._set_done("")
        self._set("choices", ())
        self._set_changes(())

    def show(self, preview: SyncReport) -> None:
        """The backend's preview: the agent's items to tick and every item's changes."""
        self._all = preview.changes
        self._loaded = True
        self._set(
            "choices",
            tuple(SeedChoice(item, self._texts.seed_name(item), self._filter) for item in preview.items),
        )
        self._filter()

    def fail(self, error: str) -> None:
        self._set_error(error)

    def finish(self, report: SyncReport) -> None:
        """The sync is done: what it changed, and where the backup went."""
        self._set_error(None)
        self._set_changes(tuple(self._line(change) for change in report.changes))
        count = len(report.changes)
        self._set_done(
            self._texts.format_with(self._texts.sync_done, count, report.backup_folder)
            if report.backup_folder is not None
            else self._texts.format_with(self._texts.sync_done_no_backup, count)
        )

    def _filter(self) -> None:
        keys = {item.key for item in self.chosen}
        self._set_changes(tuple(self._line(change) for change in self._all if change.item_key in keys))

    def _line(self, change: SyncChange) -> str:
        match change.kind:
            case SyncChangeKind.ADDED:
                kind = self._texts.sync_added
            case SyncChangeKind.REPLACED:
                kind = self._texts.sync_replaced
            case _:
                kind = self._texts.sync_removed
        return f"{kind} · {change.path}"

    def _set_changes(self, changes: tuple[str, ...]) -> None:
        self._set("changes", changes)
        self.changed("changes_text", "has_changes", "show_nothing", "can_apply")

    def _set_error(self, error: str | None) -> None:
        if self._set("error", error):
            self.changed("has_error")

    def _set_done(self, done: str) -> None:
        if self._set("done", done):
            self.changed("has_done", "show_nothing", "close_text", "can_apply")
