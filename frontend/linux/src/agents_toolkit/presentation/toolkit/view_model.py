"""Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md; the Windows client's
Components/Toolkit/ViewModels/ToolkitViewModel.cs): the switch, what the toolkit holds and when it last checked, every
subscription with its own box (connected or not), and the conflicts that wait.

Ticking the switch opens the first merge in its sheet; a box ticked while the toolkit is on opens that subscription's
merge; unticking either saves at once. The state follows toolkit.changed.
"""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Callable, Sequence
from dataclasses import dataclass

from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.toolkit.actions import ToolkitActions
from agents_toolkit.presentation.toolkit.clear_sheet import ToolkitClearSheet
from agents_toolkit.presentation.toolkit.history_rows import PAGE_PREFIX, ToolkitHistoryRow, history_row
from agents_toolkit.presentation.toolkit.history_sheet import ToolkitHistorySheet
from agents_toolkit.presentation.toolkit.merge_sheet import ToolkitMergeSheet, ToolkitSheetMode
from agents_toolkit.protocol.models import ToolkitHistoryPageInfo, ToolkitInfo
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_LOCAL = "local"
HISTORY_SHOWN = 5
"""The changes of the history the page shows (docs/toolkit-history/PLAN.md)."""
_HISTORY = ("history_rows", "has_history", "shows_history_empty")
_FACTS = (
    "has_info",
    "is_enabled",
    "can_toggle",
    "counts_text",
    "last_pass_text",
    "conflicts_text",
    "has_conflicts",
)


@dataclass(frozen=True, slots=True)
class ToolkitSubscriptionRow:
    """A subscription's box on the Toolkit page: connected or not, with what the last pass found of its folder."""

    machine_id: str | None
    account_id: str
    text: str
    """ "Work (Codex)", with the server's name for a server's."""
    is_checked: bool
    note: str | None
    """Why the last pass left it out, what it could not write, or that the server follows another computer."""

    @property
    def id(self) -> str:
        """`toolkit-subscription:<machine>/<subscription>` (docs/testing/harness/ui-ids.md)."""
        return f"toolkit-subscription:{self.machine_id or _LOCAL}/{self.account_id}"


class ToolkitViewModel(NotifyingModel):
    def __init__(self, actions: ToolkitActions, texts: Texts) -> None:
        super().__init__()
        self._actions = actions
        self._t = texts
        self._info: ToolkitInfo | None = None
        self._error: str | None = None
        self._busy = False
        self._reads = 0
        self._accounts: tuple[AccountRow, ...] = ()
        self._subscriptions: tuple[ToolkitSubscriptionRow, ...] = ()
        self._history_rows: tuple[ToolkitHistoryRow, ...] = ()
        self._history_read = False
        self._history_mark: str | None = None
        self.open_sheet: Callable[[SheetViewModel], None] | None = None
        """Shows a sheet over the settings window (set by the settings)."""
        self.folder_name: Callable[[str], str] = lambda folder: folder
        """Names a toolkit folder: `local/work` → "Work (Claude)" (set by the settings)."""
        self.conflicts_changed: Callable[[], None] | None = None
        """The conflicts appeared or went: the settings' tree shows a dot then."""

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def has_info(self) -> bool:
        return self._info is not None

    @property
    def is_enabled(self) -> bool:
        return self._info is not None and self._info.enabled

    @property
    def can_toggle(self) -> bool:
        return self.has_info and not self._busy

    @property
    def counts_text(self) -> str:
        return self._t.toolkit_counts_text(self._info.counts) if self._info is not None else ""

    @property
    def last_pass_text(self) -> str:
        info = self._info
        if info is None:
            return ""
        if info.busy:
            return self._t.toolkit_busy
        return self._t.toolkit_when(info.last_pass) if info.last_pass is not None else self._t.toolkit_never

    @property
    def has_conflicts(self) -> bool:
        return self._info is not None and len(self._info.conflicts) > 0

    @property
    def conflicts_text(self) -> str:
        """The open conflicts, a line each."""
        conflicts = self._info.conflicts if self._info is not None else ()
        return "\n".join(self._t.toolkit_conflict(conflict, self.folder_name) for conflict in conflicts)

    @property
    def subscriptions(self) -> tuple[ToolkitSubscriptionRow, ...]:
        return self._subscriptions

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def history_rows(self) -> tuple[ToolkitHistoryRow, ...]:
        """The newest changes of the history, also while the toolkit is off."""
        return self._history_rows

    @property
    def has_history(self) -> bool:
        return len(self._history_rows) > 0

    @property
    def shows_history_empty(self) -> bool:
        return self._history_read and not self._history_rows

    def show_history(self, page: ToolkitHistoryPageInfo) -> None:
        """The newest changes as the backend answered them (also the screenshots' made-up history)."""
        self._history_rows = tuple(
            history_row(self._t, record, self.folder_name, PAGE_PREFIX) for record in page.records[:HISTORY_SHOWN]
        )
        self._history_read = True
        self.changed(*_HISTORY)

    async def read_history(self) -> None:
        """The history again: the page came up, another change is the newest, the language changed."""
        try:
            self.show_history(await self._actions.toolkit_history(None, HISTORY_SHOWN))
        except BackendError as error:
            self._set_error(f"{self._t.action_error}: {error.message}")

    def open_history(self, initial: str | None = None) -> None:
        """All changes…, or a row: the history's sheet, opening the row's change."""
        sheet = ToolkitHistorySheet(self._actions, self._t, self.folder_name, initial)
        if self.open_sheet is not None:
            self.open_sheet(sheet)
        sheet.start()

    def _read_history_soon(self) -> None:
        """The history read on the running loop; a caller without one (a synchronous test) leaves it to the next."""
        try:
            asyncio.get_running_loop()
        except RuntimeError:
            return
        start(self.read_history(), _log, "toolkit: reading its history")

    def open_clear(self) -> None:
        """Clear history…: what it forgets, in a sheet, before it does."""
        if self.open_sheet is not None:
            self.open_sheet(ToolkitClearSheet(self._actions, self._t, self.show))

    def refresh(self) -> None:
        """The page came up: the toolkit as the backend has it now."""
        start(self.read(), _log, "toolkit: reading its facts")

    async def read(self) -> None:
        """Of two reads under way the later one's answer shows."""
        self._reads += 1
        read = self._reads
        try:
            info = await self._actions.toolkit_info()
        except BackendError as error:
            if read == self._reads:
                self._set_error(f"{self._t.action_error}: {error.message}")
            return
        if read == self._reads:
            self.show(info)

    def show(self, info: ToolkitInfo) -> None:
        """toolkit.changed, or an answer."""
        had = self.has_conflicts
        self._info = info
        self._set_error(info.error)
        self.changed(*_FACTS)
        self._update_subscriptions()
        if had != self.has_conflicts and self.conflicts_changed is not None:
            self.conflicts_changed()
        if not self._history_read or info.last_change != self._history_mark:
            self._history_mark = info.last_change
            self._read_history_soon()

    def show_subscriptions(self, accounts: Sequence[AccountRow]) -> None:
        """Every machine's subscriptions with their switches (the settings' rows)."""
        self._accounts = tuple(accounts)
        self._update_subscriptions()

    def show_texts(self, texts: Texts) -> None:
        self._t = texts
        self.changed("t", *_FACTS)
        self._update_subscriptions()
        self._read_history_soon()

    def toggle(self) -> None:
        """The switch: on opens the first merge in its sheet; off saves at once, every folder keeping what it holds."""
        if not self.can_toggle:
            return
        if not self.is_enabled:
            self._open(self._sheet(ToolkitSheetMode.ENABLE))
            return
        start(self._disable(), _log, "toolkit: turning it off")

    def open_resolve(self) -> None:
        """Resolve…: the open conflicts in the sheet, with no steps."""
        if self._info is None or not self._info.conflicts:
            return
        self._open(self._sheet(ToolkitSheetMode.RESOLVE, resolve=True))

    def toggle_subscription(self, row: ToolkitSubscriptionRow) -> None:
        """A box: ticked while the toolkit is on, the subscription joins in a sheet; anything else saves at once."""
        if not row.is_checked and self.is_enabled:
            self._open(
                self._sheet(
                    ToolkitSheetMode.JOIN, machine_id=row.machine_id, account_id=row.account_id, joining_name=row.text
                )
            )
            return
        start(self._save(row), _log, "toolkit: a subscription's box")

    def _sheet(
        self,
        mode: ToolkitSheetMode,
        *,
        machine_id: str | None = None,
        account_id: str | None = None,
        joining_name: str = "",
        resolve: bool = False,
    ) -> ToolkitMergeSheet:
        return ToolkitMergeSheet(
            self._actions,
            self._t,
            mode,
            self.folder_name,
            self.show,
            machine_id=machine_id,
            account_id=account_id,
            joining_name=joining_name,
            open_conflicts=self._info.conflicts if resolve and self._info is not None else None,
        )

    def _open(self, sheet: ToolkitMergeSheet) -> None:
        if self.open_sheet is not None:
            self.open_sheet(sheet)
        sheet.start()

    async def _disable(self) -> None:
        self._busy = True
        self.changed("can_toggle")
        try:
            self._reads += 1
            self.show(await self._actions.disable_toolkit())
        except BackendError as error:
            self._set_error(f"{self._t.action_error}: {error.message}")
        finally:
            self._busy = False
            self.changed("can_toggle")

    async def _save(self, row: ToolkitSubscriptionRow) -> None:
        try:
            self._set_error(
                await self._actions.set_shared_toolkit(row.machine_id, row.account_id, not row.is_checked, None)
            )
        except BackendError as error:
            self._set_error(f"{self._t.action_error}: {error.message}")

    def _set_error(self, error: str | None) -> None:
        if self._set("error", error):
            self.changed("has_error")

    def _update_subscriptions(self) -> None:
        info = self._info
        folders = {folder.folder: folder for folder in info.folders} if info is not None else {}
        foreign: set[str] = set(info.foreign) if info is not None else set()
        t = self._t
        rows: list[ToolkitSubscriptionRow] = []
        for account in self._accounts:
            folder_id = f"{account.machine_id or _LOCAL}/{account.id}"
            folder = folders.get(folder_id)
            note: str | None = None
            if account.machine_id is not None and account.machine_id in foreign:
                note = t.toolkit_foreign
            elif folder is not None and folder.unread is not None:
                note = t.format_with(t.toolkit_unread, folder.unread)
            elif folder is not None and folder.failed > 0:
                note = t.format_with(t.toolkit_failed, folder.failed)
            rows.append(
                ToolkitSubscriptionRow(
                    account.machine_id, account.id, self.folder_name(folder_id), account.shared_toolkit, note
                )
            )
        self._subscriptions = tuple(rows)
        self.changed("subscriptions")
