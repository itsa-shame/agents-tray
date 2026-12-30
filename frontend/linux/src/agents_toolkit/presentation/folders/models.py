"""The folder screens' records and rows (the Windows client's Components/Folders/Models/FolderStatus.cs,
ViewModels/ConflictRow.cs, ProblemRow.cs). Rows carry no commands: a conflict's buttons call the details view model's
keep_local(key) / keep_server(key)."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.presentation.state_level import StateLevel

REF_PREFIX = "ref:"
"""A diverged ref's key: the prefix, then the ref (a file conflict's key is its path)."""


@dataclass(frozen=True, slots=True)
class FolderStatus:
    """A mapping's state in a few words, and how much it wants the user (its colour)."""

    text: str
    level: StateLevel


@dataclass(frozen=True, slots=True)
class ConflictRow:
    """A file conflict, or a branch or tag that moved on both sides: its path or ref, what happened, and the two ways to
    resolve it (each takes `key`: a path, or `ref:` and the ref)."""

    key: str
    name: str
    text: str
    keep_local_text: str
    keep_server_text: str

    @property
    def is_ref(self) -> bool:
        return self.key.startswith(REF_PREFIX)

    @property
    def id(self) -> str:
        """The control id: `conflict:<path>` or `diverged:<ref>`."""
        return "diverged:" + self.key[len(REF_PREFIX) :] if self.is_ref else "conflict:" + self.key


@dataclass(frozen=True, slots=True)
class ProblemRow:
    """A mapping's problem in words with what to do, and the raw text behind it (Mutagen's or git's); `kind` is the
    FolderProblemKind's C# name (`Halted`), as the Windows client's id has it."""

    kind: str
    text: str
    detail: str

    @property
    def has_detail(self) -> bool:
        return len(self.detail) > 0

    @property
    def id(self) -> str:
        return "folder-problem:" + self.kind
