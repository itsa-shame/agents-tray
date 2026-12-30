"""The toolkit's sheet (docs/shared-toolkit/PLAN.md, U2, K9; the Windows client's
Components/Toolkit/ViewModels/ToolkitMergeSheetViewModel.cs).

Conflicts (a variant per conflict, the chosen one's text to read), then Changes (what each folder gets), then the
action: turn the toolkit on, connect a subscription, or, for the open conflicts alone and with no steps, apply the
choices. The changes are previewed with the choices made; when the folders changed meanwhile, the sheet comes back to
Conflicts with what is open now.
"""

from __future__ import annotations

import enum
import logging
from collections.abc import Callable
from dataclasses import dataclass, replace

from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets import sheet_step
from agents_toolkit.presentation.sheets.sheet_step import SheetStep
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.toolkit.actions import ToolkitActions
from agents_toolkit.protocol.models import ToolkitConflictInfo, ToolkitInfo
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class ToolkitSheetMode(enum.Enum):
    ENABLE = "enable"
    JOIN = "join"
    RESOLVE = "resolve"


@dataclass(frozen=True, slots=True)
class ToolkitVariantRow:
    """One answer of a conflict: its radio button and the value it keeps, to read."""

    conflict_id: str
    variant_id: str
    label: str
    body: str | None
    """The value's text; None for a removal or a restore."""

    @property
    def id(self) -> str:
        """`toolkit-variant:<conflict>:<variant>`."""
        return f"toolkit-variant:{self.conflict_id}:{self.variant_id}"


@dataclass(frozen=True, slots=True)
class ToolkitConflictRow:
    """A conflict in the sheet: what it is about, its variants, and the one chosen."""

    conflict_id: str
    title: str
    variants: tuple[ToolkitVariantRow, ...]
    chosen: str | None = None

    @property
    def id(self) -> str:
        """`toolkit-conflict:<id>`."""
        return f"toolkit-conflict:{self.conflict_id}"

    @property
    def chosen_text(self) -> str:
        """The chosen variant's text; empty before a choice and for a removal."""
        return next((variant.body or "" for variant in self.variants if variant.variant_id == self.chosen), "")


class ToolkitMergeSheet(SheetViewModel):
    def __init__(
        self,
        actions: ToolkitActions,
        texts: Texts,
        mode: ToolkitSheetMode,
        folder_name: Callable[[str], str],
        shown: Callable[[ToolkitInfo], None],
        *,
        machine_id: str | None = None,
        account_id: str | None = None,
        joining_name: str = "",
        open_conflicts: tuple[ToolkitConflictInfo, ...] | None = None,
    ) -> None:
        """`shown`: what the sheet learnt of the toolkit after its action goes to the page; for a join, the
        subscription (`machine_id`, `account_id`, its name); for a resolve, the conflicts open now."""
        super().__init__(texts)
        self._actions = actions
        self._mode = mode
        self._folder_name = folder_name
        self._shown = shown
        self._machine_id = machine_id
        self._account_id = account_id
        self._joining_name = joining_name
        self._conflicts: tuple[ToolkitConflictRow, ...] = ()
        self._changes_text = ""
        self._on_changes = False
        self._loaded = False
        self._working: str | None = None
        self._error: str | None = None
        if open_conflicts is not None:
            self._show_conflicts(open_conflicts)
            self._loaded = True

    @property
    def id(self) -> str:
        return "toolkit-merge"

    @property
    def mode(self) -> ToolkitSheetMode:
        return self._mode

    @property
    def title(self) -> str:
        t = self.t
        if self._mode == ToolkitSheetMode.ENABLE:
            return t.toolkit_enable_title
        if self._mode == ToolkitSheetMode.JOIN:
            return t.format_with(t.toolkit_join_title, self._joining_name)
        return t.toolkit_resolve_title

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        if self._mode == ToolkitSheetMode.RESOLVE:
            return ()
        steps = (("Conflicts", self.t.toolkit_step_conflicts), ("Changes", self.t.toolkit_step_changes))
        return sheet_step.path(steps, 1 if self._on_changes else 0)

    @property
    def can_go_back(self) -> bool:
        return self._on_changes and self._working is None

    @property
    def primary_text(self) -> str | None:
        t = self.t
        if not self._on_changes and self._mode != ToolkitSheetMode.RESOLVE:
            return t.next
        if self._mode == ToolkitSheetMode.ENABLE:
            return t.toolkit_enable_button
        if self._mode == ToolkitSheetMode.JOIN:
            return t.toolkit_connect_button
        return t.toolkit_apply_button

    @property
    def can_primary(self) -> bool:
        return self._working is None and self._loaded and all(row.chosen is not None for row in self._conflicts)

    @property
    def busy_text(self) -> str | None:
        return self._working

    @property
    def is_conflicts_step(self) -> bool:
        return not self._on_changes

    @property
    def is_changes_step(self) -> bool:
        return self._on_changes

    @property
    def conflicts(self) -> tuple[ToolkitConflictRow, ...]:
        return self._conflicts

    @property
    def has_conflicts(self) -> bool:
        return len(self._conflicts) > 0

    @property
    def show_no_conflicts(self) -> bool:
        """The preview came and nothing differs."""
        return self._loaded and not self._conflicts and not self._on_changes

    @property
    def changes_text(self) -> str:
        return self._changes_text

    @property
    def show_no_changes(self) -> bool:
        return self._on_changes and not self._changes_text and self._working is None

    @property
    def error(self) -> str | None:
        return self._error

    def start(self) -> None:
        """The sheet is shown: the merge's conflicts are read (a resolve is given the open ones)."""
        if self._mode != ToolkitSheetMode.RESOLVE:
            start(self._preview(False), _log, "toolkit: the merge's conflicts")

    def choose(self, conflict_id: str, variant_id: str) -> None:
        self._conflicts = tuple(
            replace(row, chosen=variant_id) if row.conflict_id == conflict_id else row for row in self._conflicts
        )
        self._raise_steps()

    def _back(self) -> None:
        self._on_changes = False
        self._raise_steps()

    def _primary(self) -> None:
        if not self._on_changes and self._mode != ToolkitSheetMode.RESOLVE:
            start(self._preview(True), _log, "toolkit: the merge's changes")
        else:
            start(self._apply(), _log, "toolkit: the merge")

    def _on_texts(self) -> None:
        self._raise_steps()

    def _choices(self) -> dict[str, str]:
        return {row.conflict_id: row.chosen for row in self._conflicts if row.chosen is not None}

    async def _preview(self, changes: bool) -> None:
        """The merge previewed: its conflicts first, then (`changes`) with the choices made."""
        self._busy(self.t.toolkit_reading)
        try:
            preview = await self._actions.toolkit_preview(
                self._machine_id, self._account_id, self._choices() if changes else None
            )
            if not changes or preview.conflicts:
                if changes:
                    self._set_error(self.t.toolkit_conflicts_changed)
                self._show_conflicts(preview.conflicts)
                self._on_changes = False
            else:
                self._changes_text = "\n".join(
                    line
                    for folder in preview.changes
                    for line in self.t.toolkit_change_lines(folder, self._folder_name)
                )
                self._on_changes = True
            self._loaded = True
        except BackendError as error:
            self._set_error(f"{self.t.action_error}: {error.message}")
        finally:
            self._busy(None)

    async def _apply(self) -> None:
        self._busy(self.t.toolkit_writing)
        try:
            if self._mode == ToolkitSheetMode.ENABLE:
                merged = await self._actions.enable_toolkit(self._choices())
                if not merged.done:
                    self._set_error(self.t.toolkit_conflicts_changed)
                    self._show_conflicts(merged.conflicts)
                    self._on_changes = False
                    return
                if merged.info is not None:
                    self._shown(merged.info)
            elif self._mode == ToolkitSheetMode.JOIN:
                refused = await self._actions.set_shared_toolkit(
                    self._machine_id, self._account_id or "", True, self._choices()
                )
                if refused is not None:
                    self._set_error(refused)
                    return
            else:
                self._shown(await self._actions.resolve_toolkit(self._choices()))
        except BackendError as error:
            self._set_error(f"{self.t.action_error}: {error.message}")
            return
        finally:
            self._busy(None)
        self.close()

    def _show_conflicts(self, conflicts: tuple[ToolkitConflictInfo, ...]) -> None:
        t = self.t
        name = self._folder_name
        self._conflicts = tuple(
            ToolkitConflictRow(
                conflict.id,
                t.toolkit_conflict(conflict, name),
                tuple(
                    ToolkitVariantRow(conflict.id, variant.id, t.toolkit_variant(conflict, variant, name), variant.text)
                    for variant in conflict.variants
                ),
            )
            for conflict in conflicts
        )
        self._raise_steps()

    def _set_error(self, error: str | None) -> None:
        self._error = error
        self.changed("error")

    def _busy(self, text: str | None) -> None:
        self._working = text
        self._raise_steps()

    def _raise_steps(self) -> None:
        self.changed(
            "is_conflicts_step",
            "is_changes_step",
            "conflicts",
            "has_conflicts",
            "show_no_conflicts",
            "changes_text",
            "show_no_changes",
        )
        self.raise_frame()
