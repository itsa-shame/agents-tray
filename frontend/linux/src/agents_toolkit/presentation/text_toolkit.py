"""The shared toolkit's texts (docs/shared-toolkit/PLAN.md; the Windows client's Resources/Texts.Toolkit.cs and
Components/Toolkit/Helpers/ToolkitWords.cs): Settings › Agents › Shared toolkit, its sheet and the Add subscription
window's switch. The backend gives kinds and raw details; these word them. Folders are named by the caller."""

from __future__ import annotations

from collections.abc import Callable
from datetime import datetime

from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import (
    NotHereReason,
    ToolkitChangeKind,
    ToolkitConflictInfo,
    ToolkitCount,
    ToolkitFolderChanges,
    ToolkitKind,
    ToolkitNote,
    ToolkitNoteKind,
    ToolkitVariantInfo,
    ToolkitVariantKind,
)

_KINDS = {
    ToolkitKind.SKILLS: "ToolkitKindSkill",
    ToolkitKind.RULES: "ToolkitKindRule",
    ToolkitKind.AGENTS: "ToolkitKindAgent",
    ToolkitKind.SERVERS: "ToolkitKindServer",
}
_CHANGES = {
    ToolkitChangeKind.ADDED: "ToolkitChangeAdded",
    ToolkitChangeKind.REPLACED: "ToolkitChangeReplaced",
    ToolkitChangeKind.REMOVED: "ToolkitChangeRemoved",
}
_NOT_HERE = {
    NotHereReason.UNSUPPORTED: "ToolkitNotHereUnsupported",
    NotHereReason.PROTECTED: "ToolkitNotHereProtected",
    NotHereReason.OTHER_OS: "ToolkitNotHereOtherOs",
}
_NOTES = {
    ToolkitNoteKind.SHELL_INJECTION: "ToolkitNoteShellInjection",
    ToolkitNoteKind.AGENT_VARIABLES: "ToolkitNoteAgentVariables",
    ToolkitNoteKind.CODEX_METADATA: "ToolkitNoteCodexMetadata",
    ToolkitNoteKind.SCOPE_LOST: "ToolkitNoteScopeLost",
    ToolkitNoteKind.UNSUPPORTED: "ToolkitNotHereUnsupported",
    ToolkitNoteKind.PROTECTED: "ToolkitNotHereProtected",
}


class ToolkitTexts(TextsBase):
    __slots__ = ()

    search_words_toolkit = Text("SearchWordsToolkit")
    settings_toolkit = Text("SettingsToolkit")
    toolkit_apply_button = Text("ToolkitApplyButton")
    toolkit_busy = Text("ToolkitBusy")
    toolkit_change_added = Text("ToolkitChangeAdded")
    toolkit_change_removed = Text("ToolkitChangeRemoved")
    toolkit_change_replaced = Text("ToolkitChangeReplaced")
    toolkit_choose_help = Text("ToolkitChooseHelp")
    toolkit_conflicts_changed = Text("ToolkitConflictsChanged")
    toolkit_conflicts_help = Text("ToolkitConflictsHelp")
    toolkit_conflicts_title = Text("ToolkitConflictsTitle")
    toolkit_connect = Text("ToolkitConnect")
    toolkit_connect_button = Text("ToolkitConnectButton")
    toolkit_counts = Text("ToolkitCounts")
    toolkit_enable = Text("ToolkitEnable")
    toolkit_enable_button = Text("ToolkitEnableButton")
    toolkit_enable_title = Text("ToolkitEnableTitle")
    toolkit_entries_field = Text("ToolkitEntriesField")
    toolkit_failed = Text("ToolkitFailed")
    toolkit_folder_name = Text("ToolkitFolderName")
    toolkit_folder_on_server = Text("ToolkitFolderOnServer")
    toolkit_foreign = Text("ToolkitForeign")
    toolkit_help = Text("ToolkitHelp")
    toolkit_join_title = Text("ToolkitJoinTitle")
    toolkit_kind_agent = Text("ToolkitKindAgent")
    toolkit_kind_rule = Text("ToolkitKindRule")
    toolkit_kind_server = Text("ToolkitKindServer")
    toolkit_kind_skill = Text("ToolkitKindSkill")
    toolkit_last_pass_field = Text("ToolkitLastPassField")
    toolkit_mass_removal = Text("ToolkitMassRemoval")
    toolkit_never = Text("ToolkitNever")
    toolkit_no_changes = Text("ToolkitNoChanges")
    toolkit_no_conflicts = Text("ToolkitNoConflicts")
    toolkit_not_here_other_os = Text("ToolkitNotHereOtherOs")
    toolkit_not_here_protected = Text("ToolkitNotHereProtected")
    toolkit_not_here_unsupported = Text("ToolkitNotHereUnsupported")
    toolkit_note_agent_variables = Text("ToolkitNoteAgentVariables")
    toolkit_note_codex_metadata = Text("ToolkitNoteCodexMetadata")
    toolkit_note_own_settings = Text("ToolkitNoteOwnSettings")
    toolkit_note_scope_lost = Text("ToolkitNoteScopeLost")
    toolkit_note_shell_injection = Text("ToolkitNoteShellInjection")
    toolkit_note_too_large = Text("ToolkitNoteTooLarge")
    toolkit_reading = Text("ToolkitReading")
    toolkit_resolve = Text("ToolkitResolve")
    toolkit_resolve_title = Text("ToolkitResolveTitle")
    toolkit_step_changes = Text("ToolkitStepChanges")
    toolkit_step_conflicts = Text("ToolkitStepConflicts")
    toolkit_subscriptions_field = Text("ToolkitSubscriptionsField")
    toolkit_unread = Text("ToolkitUnread")
    toolkit_variant_from = Text("ToolkitVariantFrom")
    toolkit_variant_remove_all = Text("ToolkitVariantRemoveAll")
    toolkit_variant_removed = Text("ToolkitVariantRemoved")
    toolkit_variant_restore = Text("ToolkitVariantRestore")
    toolkit_variant_toolkit = Text("ToolkitVariantToolkit")
    toolkit_writing = Text("ToolkitWriting")

    def toolkit_counts_text(self, counts: tuple[ToolkitCount, ...]) -> str:
        """ "skills: 4 · rules: 2 · agents: 1 · MCP servers: 3"."""
        found = {count.kind: count.count for count in counts}
        return self.format_with(self.toolkit_counts, *(found.get(kind, 0) for kind in ToolkitKind))

    def toolkit_entry(self, kind: ToolkitKind, name: str) -> str:
        """ "skill review"."""
        return f"{self.text(_KINDS[kind])} {name}"

    def toolkit_conflict(self, conflict: ToolkitConflictInfo, folder_name: Callable[[str], str]) -> str:
        """An entry's conflict by its entry; a mass removal by its folder and how many entries it lost."""
        if conflict.removed_in is not None:
            return self.format_with(self.toolkit_mass_removal, folder_name(conflict.removed_in), len(conflict.keys))
        return self.toolkit_entry(conflict.kind or ToolkitKind.SKILLS, conflict.name or conflict.id)

    def toolkit_variant(
        self, conflict: ToolkitConflictInfo, variant: ToolkitVariantInfo, folder_name: Callable[[str], str]
    ) -> str:
        """A variant's label: where its value comes from, or what choosing it does."""
        if variant.kind == ToolkitVariantKind.REMOVED:
            return self.toolkit_variant_removed if conflict.removed_in is None else self.toolkit_variant_remove_all
        if variant.kind == ToolkitVariantKind.RESTORE:
            return self.format_with(self.toolkit_variant_restore, folder_name(conflict.removed_in or ""))
        if "toolkit" in variant.folders:
            return self.toolkit_variant_toolkit
        return self.format_with(self.toolkit_variant_from, ", ".join(folder_name(folder) for folder in variant.folders))

    def toolkit_change_lines(self, folder: ToolkitFolderChanges, folder_name: Callable[[str], str]) -> tuple[str, ...]:
        """A folder's changes: its name, then a line each with why it is not written there, and the notes under it."""
        lines = [folder_name(folder.folder)]
        for change in folder.changes:
            line = f"    {self.text(_CHANGES[change.change])} · {self.toolkit_entry(change.kind, change.name)}"
            if change.not_here is not None:
                line = f"{line} — {self.text(_NOT_HERE[change.not_here])}"
            lines.append(line)
            lines.extend("        " + self.toolkit_note_text(note) for note in change.notes)
        return tuple(lines)

    def toolkit_note_text(self, note: ToolkitNote) -> str:
        detail = note.detail or ""
        match note.kind:
            case ToolkitNoteKind.AGENT_ONLY_FIELDS:
                return self.format_with(self.toolkit_note_own_settings, detail)
            case ToolkitNoteKind.TOO_LARGE:
                return self.format_with(self.toolkit_note_too_large, detail)
            case _:
                return self.text(_NOTES[note.kind])

    @staticmethod
    def toolkit_when(at: datetime) -> str:
        """When the last pass ended, local time."""
        return at.astimezone().strftime("%H:%M:%S")
