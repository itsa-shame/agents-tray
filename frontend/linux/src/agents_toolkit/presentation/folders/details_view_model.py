"""The selected mapping under Settings › Machines' folders (the Windows client's
Components/Folders/ViewModels/FolderDetailsViewModel.cs): its state and progress, the line endings and the last history
sync; its conflicts and diverged branches with "keep this computer's" / "keep the server's"; its problems worded with
their raw detail; how many own patterns it has, edited in their sheet (PatternsSheet) and saved with
`folders.setIgnores`, with git's rules shown there; Sync now.
Rebuilt from each `folders.changed`; what is being typed is kept until it is saved.

What a view watches: t, folder, has_folder, status (FolderStatus: text, level), percent, has_percent, facts, conflicts
(ConflictRow: key, id, name, text, keep_local_text, keep_server_text), has_conflicts, problems (ProblemRow: id, text,
detail, has_detail), has_problems, ignores (two-way), ignores_changed, ignores_error, has_ignores_error,
git_rules_text, has_git_rules, ignores_summary. Its controls: keep_local(key), keep_server(key), exchange() (Sync now),
unmap(), open_local() (Open folder). The Machines page calls show(folder, texts, now).
"""

from __future__ import annotations

import logging
from datetime import datetime

from agents_toolkit.domain import folders as folder_rules
from agents_toolkit.presentation.folders import folder_states, ignore_lines
from agents_toolkit.presentation.folders.actions import FoldersActions
from agents_toolkit.presentation.folders.models import REF_PREFIX, ConflictRow, FolderStatus, ProblemRow
from agents_toolkit.presentation.machines.models import csharp_name
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.text_folders import ref_name
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    FolderConflict,
    FolderKeep,
    FolderProblem,
    FolderResolution,
    FolderState,
    LineEndingChoice,
)

_log = logging.getLogger(__name__)


def _is_diverged(problem: FolderProblem) -> bool:
    return folder_rules.is_diverged(problem) and problem.ref is not None


class FolderDetailsViewModel(NotifyingModel):
    _folder: FolderState | None = None
    _status: FolderStatus = FolderStatus("", StateLevel.NORMAL)
    _percent: float | None = None
    _facts: str = ""
    _conflicts: tuple[ConflictRow, ...] = ()
    _problems: tuple[ProblemRow, ...] = ()
    _ignores: str = ""
    _ignores_error: str | None = None

    def __init__(self, actions: FoldersActions, texts: Texts) -> None:
        super().__init__()
        self._actions = actions
        self._texts = texts

    @property
    def t(self) -> Texts:
        return self._texts

    @property
    def folder(self) -> FolderState | None:
        return self._folder

    @property
    def has_folder(self) -> bool:
        return self._folder is not None

    @property
    def status(self) -> FolderStatus:
        return self._status

    @property
    def percent(self) -> float | None:
        """A pass's or a download's progress as a bar, 0 to 100; None without a known total."""
        return self._percent

    @property
    def has_percent(self) -> bool:
        return self._percent is not None

    @property
    def facts(self) -> str:
        return self._facts

    @property
    def conflicts(self) -> tuple[ConflictRow, ...]:
        return self._conflicts

    @property
    def has_conflicts(self) -> bool:
        return len(self._conflicts) > 0

    @property
    def problems(self) -> tuple[ProblemRow, ...]:
        return self._problems

    @property
    def has_problems(self) -> bool:
        return len(self._problems) > 0

    @property
    def ignores(self) -> str:
        """The own patterns as typed, one a line."""
        return self._ignores

    @ignores.setter
    def ignores(self, value: str) -> None:
        if not self._set("ignores", value):
            return
        self._set_ignores_error(None)
        self.changed("ignores_changed")

    @property
    def ignores_changed(self) -> bool:
        """What is typed differs from the saved patterns: Save is enabled."""
        folder = self._folder
        return folder is not None and ignore_lines.patterns(self._ignores) != folder.ignores

    @property
    def ignores_error(self) -> str | None:
        return self._ignores_error

    @property
    def has_ignores_error(self) -> bool:
        return self._ignores_error is not None

    @property
    def git_rules_text(self) -> str:
        folder = self._folder
        if folder is not None and folder.git_ignores:
            return "\n".join(folder.git_ignores)
        return self._texts.git_rules_none

    @property
    def has_git_rules(self) -> bool:
        return self._folder is not None and self._folder.repository

    def show(self, folder: FolderState | None, texts: Texts, now: datetime) -> None:
        """The mapping as last told (None: none selected); typed patterns stay while they differ from the saved ones."""
        shown = self._folder
        typed = (
            shown is not None
            and folder is not None
            and (shown.machine_id, shown.local_folder) == (folder.machine_id, folder.local_folder)
            and self.ignores_changed
        )
        self._texts = texts
        self.changed("t")
        if self._set("folder", folder):
            self.changed("has_folder", "git_rules_text", "has_git_rules")
        if folder is None:
            self._show_rows((), ())
            self._set("facts", "")
            self._set_percent(None)
            return
        self._set("status", folder_states.status(folder, texts))
        before_end = folder_states.is_before_first_pass_end(folder)
        self._set_percent(folder_states.percent(folder.progress) if before_end else None)
        self._set("facts", self._facts_of(folder, texts, now))
        conflicts = tuple(self._conflict_of(conflict) for conflict in folder.conflicts)
        diverged = tuple(self._diverged_of(problem, folder) for problem in folder.problems if _is_diverged(problem))
        problems = tuple(
            ProblemRow(csharp_name(p.kind.value), texts.folder_problem_text(p), p.detail.strip())
            for p in folder.problems
            if not _is_diverged(p)
        )
        self._show_rows((*conflicts, *diverged), problems)
        if not typed:
            self._ignores = ignore_lines.text(folder.ignores)
        self.changed("ignores", "ignores_changed", "git_rules_text", "ignores_summary")

    @property
    def ignores_summary(self) -> str:
        """ "Own patterns: 3", beside "Own patterns…"."""
        folder = self._folder
        return self._texts.format_with(self._texts.ignores_count, len(folder.ignores) if folder is not None else 0)

    def reset_ignores(self) -> None:
        """Cancel in the patterns' sheet: what was typed goes, the saved patterns show again."""
        folder = self._folder
        self.ignores = ignore_lines.text(folder.ignores) if folder is not None else ""
        self._set_ignores_error(None)

    def keep_local(self, key: str) -> None:
        start(self._resolve(key, FolderKeep.LOCAL), _log, "folders: keep this computer's")

    def keep_server(self, key: str) -> None:
        start(self._resolve(key, FolderKeep.SERVER), _log, "folders: keep the server's")

    def exchange(self) -> None:
        folder = self._folder
        if folder is not None:
            start(self._actions.exchange_folder(folder), _log, "folders: sync now")

    def unmap(self) -> None:
        folder = self._folder
        if folder is not None:
            start(self._actions.unmap_folder(folder), _log, "folders: unmap")

    def open_local(self) -> None:
        folder = self._folder
        if folder is not None:
            self._actions.open_folder(folder.local_folder)

    def _show_rows(self, conflicts: tuple[ConflictRow, ...], problems: tuple[ProblemRow, ...]) -> None:
        if self._set("conflicts", conflicts):
            self.changed("has_conflicts")
        if self._set("problems", problems):
            self.changed("has_problems")

    def _set_percent(self, value: float | None) -> None:
        if self._set("percent", value):
            self.changed("has_percent")

    def _set_ignores_error(self, error: str | None) -> None:
        if self._set("ignores_error", error):
            self.changed("has_ignores_error")

    @staticmethod
    def _facts_of(folder: FolderState, texts: Texts, now: datetime) -> str:
        """The copy's path, "Line endings: …" and "history synced 2m ago", one a line."""
        facts = [folder.server_folder]
        if folder.line_endings == LineEndingChoice.LF:
            facts.append(texts.line_endings_lf)
        if folder.line_endings == LineEndingChoice.CRLF:
            facts.append(texts.line_endings_crlf)
        exchanged = folder_states.exchanged_text(folder, texts, now)
        if exchanged is not None:
            facts.append(exchanged)
        return "\n".join(facts)

    def _conflict_of(self, conflict: FolderConflict) -> ConflictRow:
        texts = self._texts
        return ConflictRow(
            conflict.path, conflict.path, texts.conflict_text(conflict.kind), texts.keep_local, texts.keep_server
        )

    def _diverged_of(self, problem: FolderProblem, folder: FolderState) -> ConflictRow:
        texts = self._texts
        name = ref_name(problem.ref)
        server_copy = f"refs/agents-tray/{folder.machine_id}/heads/{name}"
        return ConflictRow(
            REF_PREFIX + (problem.ref or ""),
            name,
            texts.format_with(texts.diverged_text, name, server_copy),
            texts.keep_local,
            texts.keep_server,
        )

    async def _resolve(self, key: str, keep: FolderKeep) -> None:
        folder = self._folder
        if folder is None:
            return
        if key.startswith(REF_PREFIX):
            resolution = FolderResolution(keep=keep, ref=key[len(REF_PREFIX) :])
        else:
            resolution = FolderResolution(keep=keep, path=key)
        await self._actions.resolve_folder(folder, resolution)

    async def save_ignores_async(self) -> bool:
        """The sheet's Save: the typed patterns checked, then saved; False with the reason in `ignores_error`."""
        folder = self._folder
        if folder is None:
            return False
        patterns = ignore_lines.patterns(self._ignores)
        invalid = ignore_lines.first_invalid(patterns)
        if invalid is not None:
            self._set_ignores_error(self._texts.format_with(self._texts.ignore_invalid, invalid))
            return False
        self._set_ignores_error(await self._actions.set_folder_ignores(folder, patterns))
        return self._ignores_error is None
