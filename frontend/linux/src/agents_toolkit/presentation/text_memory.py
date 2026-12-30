"""The texts of the shared memory (docs/shared-memory/PLAN.md; the Windows client's Resources/Texts.Memory.cs): the
Memory page with the store's states and what can keep it from running, a subscription's Connect to common memory and
a server's memory line. The backend gives kinds and raw details; these word them."""

from __future__ import annotations

from datetime import datetime

from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import MEMORY_ALL_PROJECTS, MemoryProblem

_PROBLEMS = {
    MemoryProblem.UNSUPPORTED: "MemoryProblemUnsupported",
    MemoryProblem.DOWNLOAD: "MemoryProblemDownload",
    MemoryProblem.HASH_MISMATCH: "MemoryProblemHashMismatch",
    MemoryProblem.INSTALL: "MemoryProblemInstall",
    MemoryProblem.SETUP: "MemoryProblemSetup",
    MemoryProblem.START: "MemoryProblemStart",
}

_KINDS = {
    "fact": "MemoryKindFact",
    "rule": "MemoryKindRule",
    "decision": "MemoryKindDecision",
    "gotcha": "MemoryKindGotcha",
    "session": "MemoryKindSession",
    "lint-report": "MemoryKindReport",
    "": "MemoryKindNote",
}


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

    # The memory browser (docs/memory-browser/PLAN.md).
    memory_browser_title = Text("MemoryBrowserTitle")
    memory_browse = Text("MemoryBrowse")
    memory_browse_help = Text("MemoryBrowseHelp")
    memory_browser_search = Text("MemoryBrowserSearch")
    memory_browser_refresh = Text("MemoryBrowserRefresh")
    memory_browser_all_projects = Text("MemoryBrowserAllProjects")
    memory_browser_all_kinds = Text("MemoryBrowserAllKinds")
    memory_browser_all_writers = Text("MemoryBrowserAllWriters")
    memory_browser_upkeep = Text("MemoryBrowserUpkeep")
    memory_browser_count = Text("MemoryBrowserCount")
    memory_browser_empty = Text("MemoryBrowserEmpty")
    memory_browser_no_match = Text("MemoryBrowserNoMatch")
    memory_browser_choose = Text("MemoryBrowserChoose")
    memory_browser_ascending = Text("MemoryBrowserAscending")
    memory_browser_descending = Text("MemoryBrowserDescending")
    memory_sort_changed = Text("MemorySortChanged")
    memory_sort_added = Text("MemorySortAdded")
    memory_sort_title = Text("MemorySortTitle")
    memory_sort_project = Text("MemorySortProject")
    memory_sort_writer = Text("MemorySortWriter")
    memory_row_added = Text("MemoryRowAdded")
    memory_row_changed = Text("MemoryRowChanged")
    memory_page_added = Text("MemoryPageAdded")
    memory_page_changed = Text("MemoryPageChanged")
    memory_page_project = Text("MemoryPageProject")
    memory_page_kind = Text("MemoryPageKind")
    memory_page_path = Text("MemoryPagePath")
    memory_page_session = Text("MemoryPageSession")
    memory_page_versions = Text("MemoryPageVersions")
    memory_version_now = Text("MemoryVersionNow")
    memory_version_same = Text("MemoryVersionSame")
    memory_writer_agent = Text("MemoryWriterAgent")
    memory_writer_server = Text("MemoryWriterServer")
    memory_writer_import = Text("MemoryWriterImport")
    memory_writer_store = Text("MemoryWriterStore")
    memory_writer_unknown = Text("MemoryWriterUnknown")
    memory_kind_fact = Text("MemoryKindFact")
    memory_kind_rule = Text("MemoryKindRule")
    memory_kind_decision = Text("MemoryKindDecision")
    memory_kind_gotcha = Text("MemoryKindGotcha")
    memory_kind_session = Text("MemoryKindSession")
    memory_kind_report = Text("MemoryKindReport")
    memory_kind_note = Text("MemoryKindNote")
    memory_edit = Text("MemoryEdit")
    memory_save = Text("MemorySave")
    memory_save_over = Text("MemorySaveOver")
    memory_show_source = Text("MemoryShowSource")
    memory_show_markdown = Text("MemoryShowMarkdown")
    memory_read_only = Text("MemoryReadOnly")
    memory_session_note = Text("MemorySessionNote")
    memory_edit_conflict = Text("MemoryEditConflict")
    memory_drop_title = Text("MemoryDropTitle")
    memory_drop_text = Text("MemoryDropText")
    memory_drop_accept = Text("MemoryDropAccept")
    memory_writer_user = Text("MemoryWriterUser")

    # A subscription's Connect to common memory.
    memory_connect = Text("MemoryConnect")
    memory_connect_help = Text("MemoryConnectHelp")
    memory_connect_off = Text("MemoryConnectOff")
    memory_connect_codex = Text("MemoryConnectCodex")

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

    def memory_project(self, project: str) -> str:
        return self.memory_import_all_projects if project == MEMORY_ALL_PROJECTS else project

    def memory_kind(self, kind: str) -> str:
        """The store's kind of a page in words; one the tray does not know as the store spells it."""
        key = _KINDS.get(kind)
        return self.text(key) if key is not None else kind

    def memory_when_and_who(self, time: datetime, writer: str) -> str:
        """ "25.12.2026 20:53 · Claude · Work", this computer's time."""
        return f"{time.astimezone():%d.%m.%Y %H:%M} · {writer}"
