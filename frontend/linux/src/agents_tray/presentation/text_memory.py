"""The texts of the shared memory and of the copy between agents (docs/shared-memory/PLAN.md; the Windows client's
Resources/Texts.Memory.cs and Texts.Transfer.cs): the Memory page with the store's states and what can keep it from
running, a subscription's Connect to common memory, the copy form, a new subscription's sources and a server's memory
line. The backend gives kinds and raw details; these word them."""

from __future__ import annotations

from collections.abc import Callable

from agents_tray.domain import agents
from agents_tray.presentation.text_base import Text, TextsBase
from agents_tray.protocol.models import (
    AgentKind,
    MemoryProblem,
    SyncChangeKind,
    TransferChange,
    TransferKind,
    TransferNote,
    TransferNoteKind,
)

_INSTRUCTION_FILES = {AgentKind.CLAUDE: "CLAUDE.md", AgentKind.CODEX: "AGENTS.md"}
_PROBLEMS = {
    MemoryProblem.UNSUPPORTED: "MemoryProblemUnsupported",
    MemoryProblem.DOWNLOAD: "MemoryProblemDownload",
    MemoryProblem.HASH_MISMATCH: "MemoryProblemHashMismatch",
    MemoryProblem.INSTALL: "MemoryProblemInstall",
    MemoryProblem.SETUP: "MemoryProblemSetup",
    MemoryProblem.START: "MemoryProblemStart",
}
_ENTRIES = {
    TransferKind.SKILLS: "TransferEntrySkill",
    TransferKind.RULES: "TransferEntryRule",
    TransferKind.SERVERS: "TransferEntryServer",
}
_KINDS = {
    TransferKind.SKILLS: "TransferKindSkills",
    TransferKind.RULES: "TransferKindRules",
    TransferKind.SERVERS: "TransferKindServers",
}
_AGENT_NOTES = {
    TransferNoteKind.SHELL_INJECTION: "TransferNoteShellInjection",
    TransferNoteKind.AGENT_VARIABLES: "TransferNoteAgentVariables",
    TransferNoteKind.SCOPE_LOST: "TransferNoteScopeLost",
    TransferNoteKind.UNSUPPORTED: "TransferNoteUnsupported",
}


def _instructions_file(agent: AgentKind) -> str:
    """The agent's instructions for every project, by the file's name."""
    return _INSTRUCTION_FILES.get(agent, "GEMINI.md")


class MemoryTexts(TextsBase):
    __slots__ = ()

    # Settings › Agents › Memory.
    settings_memory = Text("SettingsMemory")
    search_words_memory = Text("SearchWordsMemory")
    memory_help = Text("MemoryHelp")
    memory_enable = Text("MemoryEnable")
    memory_state_field = Text("MemoryStateField")
    memory_state_off = Text("MemoryStateOff")
    memory_state_downloading = Text("MemoryStateDownloading")
    memory_state_downloading_of = Text("MemoryStateDownloadingOf")
    memory_state_starting = Text("MemoryStateStarting")
    memory_state_running = Text("MemoryStateRunning")
    memory_state_failed = Text("MemoryStateFailed")
    memory_version_field = Text("MemoryVersionField")
    memory_not_downloaded = Text("MemoryNotDownloaded")
    memory_program_field = Text("MemoryProgramField")
    memory_data_field = Text("MemoryDataField")
    memory_size_field = Text("MemorySizeField")
    memory_address_field = Text("MemoryAddressField")
    memory_retry = Text("MemoryRetry")
    memory_problem_unsupported = Text("MemoryProblemUnsupported")
    memory_problem_download = Text("MemoryProblemDownload")
    memory_problem_hash_mismatch = Text("MemoryProblemHashMismatch")
    memory_problem_install = Text("MemoryProblemInstall")
    memory_problem_setup = Text("MemoryProblemSetup")
    memory_problem_start = Text("MemoryProblemStart")

    # Clean all.
    memory_clean = Text("MemoryClean")
    memory_clean_title = Text("MemoryCleanTitle")
    memory_clean_text = Text("MemoryCleanText")
    memory_clean_accept = Text("MemoryCleanAccept")
    memory_cleaned = Text("MemoryCleaned")

    # The import of the agents' own notes.
    memory_import_title = Text("MemoryImportTitle")
    memory_import_help = Text("MemoryImportHelp")
    memory_import_find = Text("MemoryImportFind")
    memory_import_group = Text("MemoryImportGroup")
    memory_import_all_projects = Text("MemoryImportAllProjects")
    memory_import_filter = Text("MemoryImportFilter")
    memory_import_select_all = Text("MemoryImportSelectAll")
    memory_import_clear = Text("MemoryImportClear")
    memory_import_ticked = Text("MemoryImportTicked")
    memory_import_no_match = Text("MemoryImportNoMatch")
    memory_import_scanning = Text("MemoryImportScanning")
    memory_import_working = Text("MemoryImportWorking")
    memory_import_none = Text("MemoryImportNone")
    memory_import_run = Text("MemoryImportRun")
    memory_import_done = Text("MemoryImportDone")
    memory_import_failed = Text("MemoryImportFailed")

    # A subscription's Connect to common memory.
    memory_connect = Text("MemoryConnect")
    memory_connect_help = Text("MemoryConnectHelp")
    memory_connect_off = Text("MemoryConnectOff")
    memory_connect_codex = Text("MemoryConnectCodex")

    # The copy to another agent.
    transfer_button = Text("TransferButton")
    transfer_title = Text("TransferTitle")
    transfer_help = Text("TransferHelp")
    transfer_target_field = Text("TransferTargetField")
    transfer_kinds_field = Text("TransferKindsField")
    transfer_kind_skills = Text("TransferKindSkills")
    transfer_kind_rules = Text("TransferKindRules")
    transfer_kind_servers = Text("TransferKindServers")
    transfer_kind_instructions = Text("TransferKindInstructions")
    transfer_apply = Text("TransferApply")
    transfer_no_targets = Text("TransferNoTargets")
    transfer_skipped = Text("TransferSkipped")
    transfer_entry_skill = Text("TransferEntrySkill")
    transfer_entry_rule = Text("TransferEntryRule")
    transfer_entry_server = Text("TransferEntryServer")
    transfer_entry_instructions = Text("TransferEntryInstructions")
    transfer_from = Text("TransferFrom")
    transfer_note_agent_only_fields = Text("TransferNoteAgentOnlyFields")
    transfer_note_shell_injection = Text("TransferNoteShellInjection")
    transfer_note_agent_variables = Text("TransferNoteAgentVariables")
    transfer_note_codex_metadata = Text("TransferNoteCodexMetadata")
    transfer_note_scope_lost = Text("TransferNoteScopeLost")
    transfer_note_too_large = Text("TransferNoteTooLarge")
    transfer_note_shadowed = Text("TransferNoteShadowed")
    transfer_note_unsupported = Text("TransferNoteUnsupported")
    transfer_note_protected = Text("TransferNoteProtected")
    transfer_done = Text("TransferDone")
    transfer_done_no_backup = Text("TransferDoneNoBackup")

    # A new subscription's sources.
    add_sources_field = Text("AddSourcesField")
    add_sources_help = Text("AddSourcesHelp")
    add_sources_preview_field = Text("AddSourcesPreviewField")
    add_sources_nothing = Text("AddSourcesNothing")
    add_source_name = Text("AddSourceName")

    # A server's memory line on Settings › Machines.
    machine_memory_field = Text("MachineMemoryField")
    machine_memory_connected = Text("MachineMemoryConnected")
    machine_memory_unreachable = Text("MachineMemoryUnreachable")
    machine_memory_off = Text("MachineMemoryOff")
    machine_memory_none = Text("MachineMemoryNone")

    def memory_problem_text(self, problem: MemoryProblem | None) -> str:
        """What keeps the store from running, in a sentence; empty for a failure without a kind."""
        key = _PROBLEMS.get(problem) if problem is not None else None
        return self.text(key) if key is not None else ""

    def transfer_kind_name(self, kind: TransferKind, source: AgentKind, target: AgentKind) -> str:
        """A check box of the copy form: the kind, the instructions with the two files' names."""
        key = _KINDS.get(kind)
        if key is not None:
            return self.text(key)
        return self.format_with(
            self.transfer_kind_instructions, f"{_instructions_file(source)} → {_instructions_file(target)}"
        )

    def transfer_lines(
        self, change: TransferChange, target: AgentKind, source_name: Callable[[str], str], names_source: bool
    ) -> tuple[str, ...]:
        """A change in lines: "added · skill review", then one for each thing the target agent will not honour of it.
        `source_name`: a source subscription's name by its id; `names_source`: several sources, so each line says
        which one its entry comes from."""
        if change.skipped:
            verb = self.transfer_skipped
        else:
            verb = self.text("SyncReplaced" if change.change == SyncChangeKind.REPLACED else "SyncAdded")
        key = _ENTRIES.get(change.kind)
        entry = self.format_with(self.text(key), change.name) if key is not None else self.transfer_entry_instructions
        if names_source:
            entry = self.format_with(self.transfer_from, entry, source_name(change.source_id))
        agent = agents.display_name(target)
        notes = tuple("    " + self._transfer_note_text(note, agent, source_name) for note in change.notes)
        return (f"{verb} · {entry}", *notes)

    def _transfer_note_text(self, note: TransferNote, agent: str, source_name: Callable[[str], str]) -> str:
        detail = note.detail or ""
        match note.kind:
            case TransferNoteKind.AGENT_ONLY_FIELDS:
                return self.format_with(self.transfer_note_agent_only_fields, agent, detail)
            case TransferNoteKind.CODEX_METADATA:
                return self.transfer_note_codex_metadata
            case TransferNoteKind.TOO_LARGE:
                return self.format_with(self.transfer_note_too_large, agent, detail)
            case TransferNoteKind.SHADOWED:
                return self.format_with(self.transfer_note_shadowed, source_name(detail))
            case TransferNoteKind.PROTECTED:
                return self.transfer_note_protected
            case _:
                return self.format_with(self.text(_AGENT_NOTES[note.kind]), agent)
