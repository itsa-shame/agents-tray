"""A folder mapping in words (docs/protocol/types.md, FolderState; the Windows client's
Components/Folders/Helpers/FolderStates.cs): a problem first, then the conflicts, then what the synchronization does;
the progress of a download or the first pass as files and bytes, and as a fraction for a bar. The Machines page's
table, its details and the card's launch line use these; the same rules in the three clients."""

from __future__ import annotations

from datetime import datetime

from agents_toolkit.domain import folders
from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.folders.models import FolderStatus
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import FolderActivity, FolderPreparation, FolderProgress, FolderState


def status(folder: FolderState, texts: Texts) -> FolderStatus:
    """The state column: its text and how much it wants the user. A branch that moved on both sides counts with the
    conflicts (the card's mark follows the same order)."""
    if folder.activity == FolderActivity.PAUSED:
        return FolderStatus(texts.folder_paused_state, StateLevel.CAUTION)
    if any(not folders.is_diverged(problem) for problem in folder.problems):
        return FolderStatus(texts.folder_problem_state, StateLevel.CRITICAL)
    count = folders.to_resolve(folder)
    if count > 0:
        return FolderStatus(texts.conflict_count(count), StateLevel.CRITICAL)
    match folder.activity:
        case FolderActivity.PREPARING:
            return FolderStatus(preparing_text(folder, texts), StateLevel.BUSY)
        case FolderActivity.FIRST_PASS:
            shown = progress(folder.progress, texts)
            text = texts.format_with(texts.folder_first_pass, shown) if shown is not None else texts.folder_copying
            return FolderStatus(text, StateLevel.BUSY)
        case FolderActivity.SYNCING:
            return FolderStatus(texts.folder_syncing, StateLevel.BUSY)
        case FolderActivity.STOPPED:
            return FolderStatus(texts.folder_stopped_state, StateLevel.CRITICAL)
        case _:
            return FolderStatus(texts.folder_in_step, StateLevel.NORMAL)


def preparing_text(folder: FolderState, texts: Texts) -> str:
    """What a preparing mapping waits for: Mutagen's download (with its progress), the session, the history."""
    match folder.preparing:
        case FolderPreparation.DOWNLOAD:
            shown = progress(folder.progress, texts)
            return texts.format_with(texts.folder_preparing_download, shown if shown is not None else "…")
        case FolderPreparation.HISTORY:
            return texts.folder_preparing_history
        case _:
            return texts.folder_preparing_connecting


def progress(value: FolderProgress | None, texts: Texts) -> str | None:
    """ "files: 120 of 300 · 3.4 MB of 12 MB"; a download counts bytes only; None without progress. A total the backend
    does not know yet is left out ("files: 120")."""
    if value is None:
        return None
    parts: list[str] = []
    if value.files > 0 or (value.total_files or 0) > 0:
        if value.total_files is not None:
            parts.append(texts.format_with(texts.progress_files, value.files, value.total_files))
        else:
            parts.append(texts.format_with(texts.progress_files_so_far, value.files))
    if value.bytes > 0 or (value.total_bytes or 0) > 0:
        size = formatting.size(value.bytes, texts.language)
        if value.total_bytes is not None:
            parts.append(
                texts.format_with(texts.progress_bytes, size, formatting.size(value.total_bytes, texts.language))
            )
        else:
            parts.append(size)
    return " · ".join(parts) if parts else None


def percent(value: FolderProgress | None) -> float | None:
    """How far, 0 to 100, by bytes when their total is known, else by files; None when neither total is."""
    if value is None:
        return None
    if value.total_bytes is not None and value.total_bytes > 0:
        return _clamp(100.0 * value.bytes / value.total_bytes)
    if value.total_files is not None and value.total_files > 0:
        return _clamp(100.0 * value.files / value.total_files)
    return None


def is_before_first_pass_end(folder: FolderState) -> bool:
    """A mapping a launch waits for: preparing or in its first pass."""
    return folder.activity in (FolderActivity.PREPARING, FolderActivity.FIRST_PASS)


def exchanged_text(folder: FolderState, texts: Texts, now: datetime) -> str | None:
    """ "history synced 2m ago"; None before the first exchange."""
    if folder.exchanged_at is None:
        return None
    return texts.format_with(texts.history_exchanged, formatting.duration(now - folder.exchanged_at, texts.language))


def _clamp(value: float) -> float:
    return min(max(value, 0.0), 100.0)
