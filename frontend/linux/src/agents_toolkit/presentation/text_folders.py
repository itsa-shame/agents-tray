"""The texts of folder mappings: the Machines page's folders, a mapping's state, conflicts and problems, its own
patterns, the review before a folder's first copy (docs/remote-agents/ui.md; the Windows client's
Resources/Texts.Folders.cs), and sizes. The backend gives kinds and raw details; these word them."""

from __future__ import annotations

from collections.abc import Mapping
from types import MappingProxyType

from agents_toolkit.presentation import plural
from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import FolderConflictKind, FolderProblem, FolderProblemKind, FolderRefusal

_CONFLICTS: Mapping[FolderConflictKind, str] = MappingProxyType(
    {
        FolderConflictKind.BOTH_CHANGED: "ConflictBothChanged",
        FolderConflictKind.BOTH_CREATED: "ConflictBothCreated",
        FolderConflictKind.KINDS_DIFFER: "ConflictKindsDiffer",
    }
)

# A problem's text is named after its kind ("FolderProblem" + the kind's C# name); scan, transition and diverged ones
# name what they are about.
_PROBLEMS: Mapping[FolderProblemKind, str] = MappingProxyType(
    {kind: "FolderProblem" + kind.value[0].upper() + kind.value[1:] for kind in FolderProblemKind}
)

_REF_PREFIXES = ("refs/heads/", "refs/tags/")


def ref_name(reference: str | None) -> str:
    """A ref as people name it: `refs/heads/main` → `main`, `refs/tags/v1` → `v1` (C#'s Texts.RefName)."""
    if reference is None:
        return "?"
    for prefix in _REF_PREFIXES:
        if reference.startswith(prefix):
            return reference[len(prefix) :]
    return reference


class FolderTexts(TextsBase):
    __slots__ = ()

    machine_folders_field = Text("MachineFoldersField")
    machine_folders_help = Text("MachineFoldersHelp")
    column_local_folder = Text("ColumnLocalFolder")
    resume_not_mapped = Text("ResumeNotMapped")
    column_server_folder = Text("ColumnServerFolder")
    add_folder_mapping = Text("AddFolderMapping")
    unmap_folder = Text("UnmapFolder")
    exchange_now = Text("ExchangeNow")
    no_folders = Text("NoFolders")
    folder_preparing_download = Text("FolderPreparingDownload")
    folder_preparing_connecting = Text("FolderPreparingConnecting")
    folder_preparing_history = Text("FolderPreparingHistory")
    folder_first_pass = Text("FolderFirstPass")
    folder_copying = Text("FolderCopying")
    folder_in_step = Text("FolderInStep")
    folder_syncing = Text("FolderSyncing")
    folder_paused_state = Text("FolderPausedState")
    folder_stopped_state = Text("FolderStoppedState")
    folder_problem_state = Text("FolderProblemState")
    conflicts_one = Text("ConflictsOne")
    conflicts_few = Text("ConflictsFew")
    conflicts_many = Text("ConflictsMany")
    progress_files = Text("ProgressFiles")
    progress_files_so_far = Text("ProgressFilesSoFar")
    progress_bytes = Text("ProgressBytes")
    history_exchanged = Text("HistoryExchanged")
    line_endings_lf = Text("LineEndingsLf")
    line_endings_crlf = Text("LineEndingsCrlf")
    conflicts_field = Text("ConflictsField")
    conflicts_help = Text("ConflictsHelp")
    column_conflict = Text("ColumnConflict")
    conflict_both_changed = Text("ConflictBothChanged")
    conflict_both_created = Text("ConflictBothCreated")
    conflict_kinds_differ = Text("ConflictKindsDiffer")
    conflict_other = Text("ConflictOther")
    keep_local = Text("KeepLocal")
    keep_server = Text("KeepServer")
    diverged_field = Text("DivergedField")
    diverged_text = Text("DivergedText")
    problems_field = Text("ProblemsField")
    ignores_field = Text("IgnoresField")
    ignores_help = Text("IgnoresHelp")
    save_ignores = Text("SaveIgnores")
    ignore_invalid = Text("IgnoreInvalid")
    git_rules_field = Text("GitRulesField")
    git_rules_none = Text("GitRulesNone")
    unmap_title = Text("UnmapTitle")
    unmap_text = Text("UnmapText")
    unmap_keep_copy = Text("UnmapKeepCopy")
    unmap_delete_copy = Text("UnmapDeleteCopy")

    # The review before a folder's first copy to a server.
    access_title = Text("AccessTitle")
    access_intro = Text("AccessIntro")
    access_shared = Text("AccessShared")
    access_servers_field = Text("AccessServersField")
    access_secret = Text("AccessSecret")
    access_other_field = Text("AccessOtherField")
    access_guides = Text("AccessGuides")
    access_memory = Text("AccessMemory")
    access_memory_detail = Text("AccessMemoryDetail")
    access_sessions = Text("AccessSessions")
    access_sessions_detail = Text("AccessSessionsDetail")
    access_confirm = Text("AccessConfirm")
    review_title = Text("ReviewTitle")
    review_intro = Text("ReviewIntro")
    review_repository = Text("ReviewRepository")
    review_plain_folder = Text("ReviewPlainFolder")
    review_ignored_now = Text("ReviewIgnoredNow")
    review_ignored_more = Text("ReviewIgnoredMore")
    review_own_help = Text("ReviewOwnHelp")
    review_crlf_title = Text("ReviewCrlfTitle")
    review_crlf_text = Text("ReviewCrlfText")
    review_crlf_lf = Text("ReviewCrlfLf")
    review_crlf_lf_detail = Text("ReviewCrlfLfDetail")
    review_crlf_keep = Text("ReviewCrlfKeep")
    review_crlf_keep_detail = Text("ReviewCrlfKeepDetail")
    review_crlf_uncommitted = Text("ReviewCrlfUncommitted")
    review_confirm_launch = Text("ReviewConfirmLaunch")
    review_confirm_map = Text("ReviewConfirmMap")
    review_first_pass_note = Text("ReviewFirstPassNote")
    refusal_folder_missing = Text("RefusalFolderMissing")
    refusal_line_endings_needed = Text("RefusalLineEndingsNeeded")
    refusal_uncommitted_changes = Text("RefusalUncommittedChanges")
    refusal_git_failed = Text("RefusalGitFailed")

    # Sizes (formatting.size): a number, then the unit.
    size_bytes = Text("SizeBytes")
    size_kilobytes = Text("SizeKilobytes")
    size_megabytes = Text("SizeMegabytes")
    size_gigabytes = Text("SizeGigabytes")

    # Each problem's own text (folder_problem_text picks it by kind).
    folder_problem_connection = Text("FolderProblemConnection")
    folder_problem_daemon = Text("FolderProblemDaemon")
    folder_problem_diverged = Text("FolderProblemDiverged")
    folder_problem_download = Text("FolderProblemDownload")
    folder_problem_git_missing = Text("FolderProblemGitMissing")
    folder_problem_halted = Text("FolderProblemHalted")
    folder_problem_history = Text("FolderProblemHistory")
    folder_problem_history_waits = Text("FolderProblemHistoryWaits")
    folder_problem_scan = Text("FolderProblemScan")
    folder_problem_session = Text("FolderProblemSession")
    folder_problem_transition = Text("FolderProblemTransition")
    folder_problem_unsupported = Text("FolderProblemUnsupported")

    def conflict_count(self, n: int) -> str:
        """ "1 conflict", "3 конфликта"."""
        return f"{n} {plural.pick(self.language, n, self.conflicts_one, self.conflicts_few, self.conflicts_many)}"

    def conflict_text(self, kind: FolderConflictKind) -> str:
        """A conflict's shape in words."""
        return self.text(_CONFLICTS.get(kind, "ConflictOther"))

    def folder_problem_text(self, problem: FolderProblem) -> str:
        """A mapping's problem in words, with what to do; its raw detail is shown apart."""
        text = self.text(_PROBLEMS[problem.kind])
        match problem.kind:
            case FolderProblemKind.SCAN | FolderProblemKind.TRANSITION:
                return self.format_with(text, problem.path if problem.path is not None else "?")
            case FolderProblemKind.DIVERGED:
                return self.format_with(text, ref_name(problem.ref))
            case _:
                return text

    def refusal_text(self, reason: FolderRefusal, detail: str) -> str:
        """Why `folders.map` made no mapping, with its raw detail where it names something."""
        match reason:
            case FolderRefusal.FOLDER_MISSING:
                return self.refusal_folder_missing
            case FolderRefusal.LINE_ENDINGS_NEEDED:
                return self.refusal_line_endings_needed
            case FolderRefusal.UNCOMMITTED_CHANGES:
                return self.refusal_uncommitted_changes
            case FolderRefusal.INVALID_IGNORE:
                return self.format_with(self.ignore_invalid, detail)
            case _:
                return self.format_with(self.refusal_git_failed, detail)
