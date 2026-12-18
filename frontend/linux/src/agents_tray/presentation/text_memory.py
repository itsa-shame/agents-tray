"""The texts of the shared memory (docs/shared-memory/PLAN.md; the Windows client's Resources/Texts.Memory.cs): the
Memory page with the store's states and what can keep it from running, a subscription's Connect to common memory and
a server's memory line. The backend gives kinds and raw details; these word them."""

from __future__ import annotations

from agents_tray.presentation.text_base import Text, TextsBase
from agents_tray.protocol.models import MemoryProblem

_PROBLEMS = {
    MemoryProblem.UNSUPPORTED: "MemoryProblemUnsupported",
    MemoryProblem.DOWNLOAD: "MemoryProblemDownload",
    MemoryProblem.HASH_MISMATCH: "MemoryProblemHashMismatch",
    MemoryProblem.INSTALL: "MemoryProblemInstall",
    MemoryProblem.SETUP: "MemoryProblemSetup",
    MemoryProblem.START: "MemoryProblemStart",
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
