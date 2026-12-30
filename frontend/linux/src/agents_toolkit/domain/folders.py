"""The folder mappings' rules a client applies (docs/protocol/README.md, Folders; types.md, FolderActivity;
Domain/Folders/FolderIgnores.cs, FolderReview.cs): the mapping a server's session works in, the mark its row shows,
what wants resolving, and which own patterns Mutagen would read.

A mapping is worded by its problems first, then its conflicts, then its activity; a paused one (its server cannot be
reached) says so before its problems, which then are the lost connection's. A branch that moved on both sides counts
with the conflicts (it is resolved the same way, R7), not with the problems.
"""

from __future__ import annotations

import enum
from collections.abc import Iterable, Mapping
from types import MappingProxyType

from agents_toolkit.protocol.models import (
    ActiveSession,
    FolderActivity,
    FolderProblem,
    FolderProblemKind,
    FolderState,
    is_local_machine,
)

MAX_IGNORED_NOW = 200
"""The paths git ignores now that a review lists at most (FolderReview.MaxIgnoredNow)."""

MAX_IGNORE_LENGTH = 1024
"""Longest own pattern accepted (FolderIgnores.MaxLength)."""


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
    """Paused, then a problem, then conflicts (a diverged branch too), then preparing, the first pass or stopped; None
    in step or syncing."""
    if folder.activity is FolderActivity.PAUSED:
        return FolderMark.PAUSED
    if any(not is_diverged(problem) for problem in folder.problems):
        return FolderMark.PROBLEM
    if needs_resolving(folder):
        return FolderMark.CONFLICTS
    return _BY_ACTIVITY.get(folder.activity)


def is_diverged(problem: FolderProblem) -> bool:
    """A branch or tag that moved on both sides: resolved like a conflict, not a problem of the synchronization."""
    return problem.kind is FolderProblemKind.DIVERGED


def needs_resolving(folder: FolderState | None) -> bool:
    """The folder has conflicts or a branch that moved on both sides: something for the user to resolve."""
    return folder is not None and (bool(folder.conflicts) or any(is_diverged(p) for p in folder.problems))


def to_resolve(folder: FolderState) -> int:
    """How many things to resolve: the conflicts and the branches that moved on both sides."""
    return len(folder.conflicts) + sum(1 for problem in folder.problems if is_diverged(problem))


def is_valid_ignore(pattern: str | None) -> bool:
    """A pattern Mutagen accepts, as far as it can be told here (FolderIgnores.IsValid): one line of a sane length, not
    empty, not `!` alone, not the folder itself (`/`), brackets closed."""
    if pattern is None or not 0 < len(pattern) <= MAX_IGNORE_LENGTH or not pattern.strip():
        return False
    if any(ord(char) < 0x20 or 0x7F <= ord(char) <= 0x9F for char in pattern):
        return False
    body = pattern[1:] if pattern[0] == "!" else pattern
    trimmed = body.strip("/")
    return len(trimmed) > 0 and trimmed != "." and _balanced(body)


def _balanced(pattern: str) -> bool:
    """Every `[` and `{` closed (an escaped one does not count), as Mutagen's matcher requires."""
    square = curly = 0
    index = 0
    while index < len(pattern):
        char = pattern[index]
        if char == "\\":
            index += 1
        elif char == "[":
            square += 1
        elif char == "]" and square > 0:
            square -= 1
        elif char == "{":
            curly += 1
        elif char == "}" and curly > 0:
            curly -= 1
        index += 1
    return square == 0 and curly == 0
