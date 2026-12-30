"""The journal of a test run (Storage/ActionJournal.cs, Models/JournalEntry.cs, JournalOrigin.cs).

Every entry is numbered, appended to `ui-actions.jsonl` in the artifacts folder (one JSON object per line) and handed
to the subscribers (the control connections, which send it as a `journal` notification). Everything runs on the main
loop, so the journal needs no lock.
"""

from __future__ import annotations

import dataclasses
import enum
import logging
from collections.abc import Callable, Mapping
from dataclasses import dataclass
from datetime import UTC, datetime
from pathlib import Path
from typing import TextIO

from agents_toolkit.events import Unsubscribe
from agents_toolkit.testengine import rpc_json

HIDDEN_TEXT = "(hidden)"
"""What the journal says was typed into a password box, whose text the engine never reports (a setup login's
password: docs/remote-agents/ui.md U6)."""

_log = logging.getLogger(__name__)

FILE_NAME = "ui-actions.jsonl"


class JournalOrigin(enum.StrEnum):
    """Who caused a journaled event."""

    USER = "user"
    """A person's input caught from the controls' own events."""
    ENGINE = "engine"
    """The engine, on a client's order."""
    APP = "app"
    """The app itself: a window it opened, a menu it showed, a dialog it asked."""


@dataclass(frozen=True, slots=True, kw_only=True)
class JournalEntry:
    """One line of the journal.

    kind: `action` (a control was used), `window` (opened / closed), `menu` (shown / chosen), `dialog` (asked /
        answered), `picker`, `hotkey`, `shell` (the tray, the card shown or hidden, a session focused), `note`.
    target: the control's AutomationId path from its window, segments joined by " > ".
    before / after: the control's properties before and after the action (or at the moment of a person's input).
    seq / time: given by ActionJournal.append.
    """

    origin: JournalOrigin
    kind: str
    action: str | None = None
    window: str | None = None
    target: str | None = None
    element_type: str | None = None
    args: Mapping[str, object] | None = None
    before: Mapping[str, object] | None = None
    after: Mapping[str, object] | None = None
    seq: int = 0
    time: datetime | None = None

    def to_json(self) -> dict[str, object]:
        """The entry as the wire has it: camelCase names, nulls left out (a C# record)."""
        values: dict[str, object] = {}
        for field in dataclasses.fields(self):
            value: object = getattr(self, field.name)
            if value is None:
                continue
            if isinstance(value, JournalOrigin):
                value = value.value
            elif isinstance(value, datetime):
                value = value.isoformat()
            values[rpc_json.camel(field.name)] = value
        return values


type Subscriber = Callable[[JournalEntry], None]


class ActionJournal:
    def __init__(self, artifacts_dir: Path) -> None:
        artifacts_dir.mkdir(parents=True, exist_ok=True)
        self.file_path = artifacts_dir / FILE_NAME
        self._writer: TextIO | None = self.file_path.open("a", encoding="utf-8")
        self._subscribers: list[Subscriber] = []
        self._seq = 0

    def append(self, entry: JournalEntry) -> JournalEntry:
        """Numbers the entry, writes it and tells the subscribers; returns it as written."""
        self._seq += 1
        written = dataclasses.replace(entry, seq=self._seq, time=datetime.now(UTC))
        if self._writer is None:
            return written
        self._writer.write(rpc_json.dumps(written.to_json()) + "\n")
        self._writer.flush()
        for subscriber in tuple(self._subscribers):
            try:
                subscriber(written)
            except Exception:
                # A client that went away; its connection unsubscribes as it closes.
                _log.warning("test engine: a journal subscriber failed", exc_info=True)
        return written

    def subscribe(self, subscriber: Subscriber) -> Unsubscribe:
        """Hands every entry from now on to `subscriber` until the returned function is called."""
        self._subscribers.append(subscriber)

        def unsubscribe() -> None:
            if subscriber in self._subscribers:
                self._subscribers.remove(subscriber)

        return unsubscribe

    def close(self) -> None:
        self._subscribers.clear()
        if self._writer is not None:
            self._writer.close()
            self._writer = None
