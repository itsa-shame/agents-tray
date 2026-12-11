"""The folder mappings' rules a client applies (docs/protocol/README.md, Folders; types.md, FolderActivity): the review
of a new mapping answered unattended, the mapping a server's session works in, and the mark its row shows.

A mapping is worded by its problems first, then its conflicts, then its activity; a paused one (its server cannot be
reached) says so before its problems, which then are the lost connection's.
"""

from __future__ import annotations

import enum
from collections.abc import Iterable, Mapping
from types import MappingProxyType

from agents_tray.protocol.models import (
    ActiveSession,
    FolderActivity,
    FolderAnswers,
    FolderReview,
    FolderState,
    LineEndingChoice,
    is_local_machine,
)


class FolderMark(enum.Enum):
    """What a server's session row says about its folder's files; in step or syncing says nothing."""

    PAUSED = enum.auto()
    PROBLEM = enum.auto()
    CONFLICTS = enum.auto()
    PREPARING = enum.auto()
    FIRST_PASS = enum.auto()
    STOPPED = enum.auto()


_BY_ACTIVITY: Mapping[FolderActivity, FolderMark] = MappingProxyType(
    {
        FolderActivity.PREPARING: FolderMark.PREPARING,
        FolderActivity.FIRST_PASS: FolderMark.FIRST_PASS,
        FolderActivity.STOPPED: FolderMark.STOPPED,
    }
)


def default_answers(review: FolderReview) -> FolderAnswers:
    """The review confirmed as proposed, without asking: its own patterns, and a working tree with CRLF endings kept
    as it is (`crlf`: the copy's repository converts them), `none` without one."""
    endings = LineEndingChoice.CRLF if review.crlf is not None else LineEndingChoice.NONE
    return FolderAnswers(ignores=review.ignores, line_endings=endings)


def mapping_of(folders: Iterable[FolderState], session: ActiveSession) -> FolderState | None:
    """The mapping a server's session works in: its server's, whose copy is the session's folder; None for a session
    of this computer or in a folder no mapping holds."""
    if is_local_machine(session.machine_id):
        return None
    return next(
        (
            folder
            for folder in folders
            if folder.machine_id == session.machine_id and folder.server_folder == session.cwd
        ),
        None,
    )


def mark_of(folder: FolderState) -> FolderMark | None:
    """Paused, then a problem, then conflicts, then preparing, the first pass or stopped; None in step or syncing."""
    if folder.activity is FolderActivity.PAUSED:
        return FolderMark.PAUSED
    if folder.problems:
        return FolderMark.PROBLEM
    if folder.conflicts:
        return FolderMark.CONFLICTS
    return _BY_ACTIVITY.get(folder.activity)
