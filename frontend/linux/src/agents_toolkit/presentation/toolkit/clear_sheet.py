"""Clear history… (docs/toolkit-history/PLAN.md, H-U1; the Windows client's
Components/Toolkit/ViewModels/ToolkitClearSheetViewModel.cs): what clearing forgets and what stays, and the action.
The history then starts again from the present set."""

from __future__ import annotations

import logging
from collections.abc import Callable

from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.toolkit.actions import ToolkitActions
from agents_toolkit.protocol.models import ToolkitInfo
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class ToolkitClearSheet(SheetViewModel):
    def __init__(self, actions: ToolkitActions, texts: Texts, cleared: Callable[[ToolkitInfo], None]) -> None:
        super().__init__(texts)
        self._actions = actions
        self._cleared = cleared
        self._working = False
        self._error: str | None = None

    @property
    def id(self) -> str:
        return "toolkit-clear"

    @property
    def title(self) -> str:
        return self.t.toolkit_clear_title

    @property
    def primary_text(self) -> str | None:
        return self.t.toolkit_clear_button

    @property
    def primary_id(self) -> str:
        return "toolkit-clear-history"

    @property
    def can_primary(self) -> bool:
        return not self._working

    @property
    def error(self) -> str | None:
        return self._error

    def _primary(self) -> None:
        start(self._clear(), _log, "toolkit: clearing its history")

    async def _clear(self) -> None:
        self._working = True
        self.raise_frame()
        try:
            self._cleared(await self._actions.clear_toolkit_history())
            self.close()
        except BackendError as error:
            self._error = f"{self.t.action_error}: {error.message}"
            self.changed("error")
        finally:
            self._working = False
            self.raise_frame()
