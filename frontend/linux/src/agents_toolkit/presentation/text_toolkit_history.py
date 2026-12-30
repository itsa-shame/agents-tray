"""The shared toolkit history's texts (docs/toolkit-history/PLAN.md; the Windows client's
Resources/Texts.ToolkitHistory.cs and Components/Toolkit/Helpers/ToolkitHistoryWords.cs): the Toolkit page's History
part, the history's sheet and Clear history. Folders are named by the caller; one no longer known by the names the
record kept."""

from __future__ import annotations

from collections.abc import Callable, Sequence
from dataclasses import dataclass
from datetime import datetime

from agents_toolkit.presentation.text_base import Text
from agents_toolkit.presentation.text_toolkit import ToolkitTexts
from agents_toolkit.protocol.models import (
    ToolkitDiffLineKind,
    ToolkitHistoryCause,
    ToolkitHistoryChange,
    ToolkitHistoryEntryInfo,
    ToolkitHistoryRecordInfo,
    ToolkitKind,
    ToolkitTextDiff,
    ToolkitTextKind,
)

_SHOWN_ENTRIES = 3
"""The entries a line names before it ends with "…"."""

_CAUSES = {
    ToolkitHistoryCause.STARTED: "ToolkitCauseStarted",
    ToolkitHistoryCause.PASS: "ToolkitCausePass",
    ToolkitHistoryCause.MERGE: "ToolkitCauseMerge",
    ToolkitHistoryCause.JOIN: "ToolkitCauseJoin",
    ToolkitHistoryCause.RESOLVE: "ToolkitCauseResolve",
    ToolkitHistoryCause.RESTORE: "ToolkitCauseRestore",
    ToolkitHistoryCause.UNDO: "ToolkitCauseUndo",
    ToolkitHistoryCause.OFF: "ToolkitCauseOff",
}
_CHANGES = {
    ToolkitHistoryChange.ADDED: "ToolkitHistoryAdded",
    ToolkitHistoryChange.CHANGED: "ToolkitHistoryChanged",
    ToolkitHistoryChange.REMOVED: "ToolkitHistoryRemoved",
}
_AGENTS = {"claude": "Claude", "codex": "Codex", "agy": "Antigravity"}


@dataclass(frozen=True, slots=True)
class ToolkitDiffRow:
    """A line of an entry's diff as the history's sheet shows it: a part's heading, a changed or unchanged line with
    its sign, or a note (a binary file's sizes, line endings, a gap between hunks)."""

    index: int
    text: str
    is_header: bool = False
    is_added: bool = False
    is_removed: bool = False

    @property
    def id(self) -> str:
        """`toolkit-diff-line:<index>`."""
        return f"toolkit-diff-line:{self.index}"


class ToolkitHistoryTexts(ToolkitTexts):
    __slots__ = ()

    toolkit_cause_join = Text("ToolkitCauseJoin")
    toolkit_cause_merge = Text("ToolkitCauseMerge")
    toolkit_cause_off = Text("ToolkitCauseOff")
    toolkit_cause_pass = Text("ToolkitCausePass")
    toolkit_cause_resolve = Text("ToolkitCauseResolve")
    toolkit_cause_restore = Text("ToolkitCauseRestore")
    toolkit_cause_started = Text("ToolkitCauseStarted")
    toolkit_cause_undo = Text("ToolkitCauseUndo")
    toolkit_clear_button = Text("ToolkitClearButton")
    toolkit_clear_help = Text("ToolkitClearHelp")
    toolkit_clear_title = Text("ToolkitClearTitle")
    toolkit_diff_binary = Text("ToolkitDiffBinary")
    toolkit_diff_line_endings = Text("ToolkitDiffLineEndings")
    toolkit_history_added = Text("ToolkitHistoryAdded")
    toolkit_history_all = Text("ToolkitHistoryAll")
    toolkit_history_all_entries = Text("ToolkitHistoryAllEntries")
    toolkit_history_changed = Text("ToolkitHistoryChanged")
    toolkit_history_clear = Text("ToolkitHistoryClear")
    toolkit_history_empty = Text("ToolkitHistoryEmpty")
    toolkit_history_field = Text("ToolkitHistoryField")
    toolkit_history_filter = Text("ToolkitHistoryFilter")
    toolkit_history_from = Text("ToolkitHistoryFrom")
    toolkit_history_help = Text("ToolkitHistoryHelp")
    toolkit_history_more = Text("ToolkitHistoryMore")
    toolkit_history_no_diff = Text("ToolkitHistoryNoDiff")
    toolkit_history_only_entry = Text("ToolkitHistoryOnlyEntry")
    toolkit_history_reading = Text("ToolkitHistoryReading")
    toolkit_history_removed = Text("ToolkitHistoryRemoved")
    toolkit_history_restore = Text("ToolkitHistoryRestore")
    toolkit_history_restored = Text("ToolkitHistoryRestored")
    toolkit_history_select = Text("ToolkitHistorySelect")
    toolkit_history_title = Text("ToolkitHistoryTitle")
    toolkit_history_undo = Text("ToolkitHistoryUndo")
    toolkit_history_undo_leaves = Text("ToolkitHistoryUndoLeaves")
    toolkit_history_undo_takes = Text("ToolkitHistoryUndoTakes")
    toolkit_history_undone = Text("ToolkitHistoryUndone")
    toolkit_history_undone_left = Text("ToolkitHistoryUndoneLeft")
    toolkit_history_writing = Text("ToolkitHistoryWriting")
    toolkit_text_body = Text("ToolkitTextBody")
    toolkit_text_hidden = Text("ToolkitTextHidden")
    toolkit_text_instructions = Text("ToolkitTextInstructions")
    toolkit_text_native = Text("ToolkitTextNative")
    toolkit_text_settings = Text("ToolkitTextSettings")

    def toolkit_cause(self, cause: ToolkitHistoryCause) -> str:
        return self.text(_CAUSES[cause])

    def toolkit_history_change(self, change: ToolkitHistoryChange) -> str:
        return self.text(_CHANGES[change])

    def toolkit_record_title(self, record: ToolkitHistoryRecordInfo, folder_name: Callable[[str], str]) -> str:
        """ "Changed in a subscription · from Main (Claude)"."""
        origins = list(dict.fromkeys(origin for entry in record.entries for origin in entry.origins))
        cause = self.toolkit_cause(record.cause)
        if not origins:
            return cause
        names = ", ".join(self.toolkit_history_folder(record, origin, folder_name) for origin in origins)
        return f"{cause} · {self.format_with(self.toolkit_history_from, names)}"

    def toolkit_record_entries(self, entries: Sequence[ToolkitHistoryEntryInfo]) -> str:
        """ "skill review — changed · rule style — added · …"."""
        shown = [self.toolkit_history_entry(entry.kind, entry.name, entry.change) for entry in entries[:_SHOWN_ENTRIES]]
        if len(entries) > _SHOWN_ENTRIES:
            shown.append("…")
        return " · ".join(shown)

    def toolkit_history_entry(self, kind: ToolkitKind, name: str, change: ToolkitHistoryChange) -> str:
        """ "skill review — changed"."""
        return f"{self.toolkit_entry(kind, name)} — {self.toolkit_history_change(change)}"

    def toolkit_key_text(self, key: str) -> str:
        """An entry from its written key (`skills/review`): "skill review"."""
        kind, slash, name = key.partition("/")
        if not slash:
            return key
        try:
            return self.toolkit_entry(ToolkitKind(kind), name)
        except ValueError:
            return key

    def toolkit_history_folder(
        self, record: ToolkitHistoryRecordInfo, folder_id: str, folder_name: Callable[[str], str]
    ) -> str:
        """A folder by today's names; one no longer known by the names the record kept."""
        name = folder_name(folder_id)
        kept = next((folder for folder in record.folders if folder.id == folder_id), None)
        if name != folder_id or kept is None:
            return name
        return kept.subscription if kept.machine is None else f"{kept.subscription} · {kept.machine}"

    def toolkit_part(self, text: ToolkitTextDiff) -> str:
        """A part of an entry: a skill's file by its path, else its kind ("Claude's own file")."""
        match text.kind:
            case ToolkitTextKind.FILE:
                return text.name
            case ToolkitTextKind.BODY:
                return self.toolkit_text_body
            case ToolkitTextKind.INSTRUCTIONS:
                return self.toolkit_text_instructions
            case ToolkitTextKind.SETTINGS:
                return self.toolkit_text_settings
            case ToolkitTextKind.NATIVE:
                return self.format_with(self.toolkit_text_native, toolkit_agent(text.name))
            case ToolkitTextKind.HIDDEN_NATIVE:
                return self.format_with(self.toolkit_text_hidden, toolkit_agent(text.name))

    def toolkit_diff_rows(self, texts: Sequence[ToolkitTextDiff]) -> tuple[ToolkitDiffRow, ...]:
        """An entry's diff as lines: each part's heading, its hunks with a gap between them, or a note."""
        rows: list[tuple[str, bool, bool, bool]] = []
        for text in texts:
            rows.append((f"{self.toolkit_part(text)} — {self.toolkit_history_change(text.change)}", True, False, False))
            if text.binary:
                sizes = self.format_with(self.toolkit_diff_binary, _size(text.old_size), _size(text.new_size))
                rows.append((sizes, False, False, False))
            elif text.only_line_endings:
                rows.append((self.toolkit_diff_line_endings, False, False, False))
            for index, hunk in enumerate(text.hunks):
                if index > 0:
                    rows.append(("⋯", False, False, False))
                for line in hunk.lines:
                    match line.kind:
                        case ToolkitDiffLineKind.ADDED:
                            rows.append(("+ " + line.text, False, True, False))
                        case ToolkitDiffLineKind.REMOVED:
                            rows.append(("− " + line.text, False, False, True))
                        case ToolkitDiffLineKind.CONTEXT:
                            rows.append(("  " + line.text, False, False, False))
        return tuple(ToolkitDiffRow(index, *row) for index, row in enumerate(rows))

    @staticmethod
    def toolkit_history_when(at: datetime) -> str:
        """When a change was recorded, local time: "18.12 10:15"."""
        return at.astimezone().strftime("%d.%m %H:%M")


def toolkit_agent(format_name: str) -> str:
    """The agent of a native format (`claude-rule`, `codex-agent`, `agy-server`)."""
    return _AGENTS.get(format_name.split("-", 1)[0], format_name)


def _size(size: int | None) -> str:
    return "—" if size is None else str(size)
