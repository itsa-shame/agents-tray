"""What the Toolkit page and its sheet ask of the shell (the Windows client's
Components/Toolkit/ViewModels/IToolkitActions.cs): the calls over the backend's `toolkit.*`, which raise the backend's
`BackendError` for the page or the sheet to word. Implemented by presentation.shell.agent_actions.AgentActions; called
on the main loop."""

from __future__ import annotations

from collections.abc import Mapping
from typing import Protocol

from agents_toolkit.protocol.models import (
    ToolkitChangeInfo,
    ToolkitHistoryPageInfo,
    ToolkitInfo,
    ToolkitMergeResult,
    ToolkitPreviewInfo,
    ToolkitUndoResult,
)


class ToolkitActions(Protocol):
    async def toolkit_info(self) -> ToolkitInfo:
        """The toolkit as the last pass left it (toolkit.info)."""
        ...

    async def toolkit_preview(
        self, machine_id: str | None, joining: str | None, choices: Mapping[str, str] | None
    ) -> ToolkitPreviewInfo:
        """What a merge would do: the first one (no `joining`), or a subscription joining (toolkit.mergePreview)."""
        ...

    async def enable_toolkit(self, choices: Mapping[str, str]) -> ToolkitMergeResult:
        """The first merge with the choices, then the setting (toolkit.enable)."""
        ...

    async def disable_toolkit(self) -> ToolkitInfo:
        """The setting off; the folders keep what they hold (toolkit.disable)."""
        ...

    async def resolve_toolkit(self, choices: Mapping[str, str]) -> ToolkitInfo:
        """The open conflicts settled (toolkit.resolve)."""
        ...

    async def set_shared_toolkit(
        self, machine_id: str | None, account_id: str, connected: bool, choices: Mapping[str, str] | None = None
    ) -> str | None:
        """A subscription connected (joining as a merge with the choices) or taken off; the refusal in words, or
        None (subscriptions.setSharedToolkit)."""
        ...

    async def toolkit_history(self, before: str | None, limit: int, key: str | None = None) -> ToolkitHistoryPageInfo:
        """A page of the history, the newest change first (toolkit.history; docs/toolkit-history/PLAN.md)."""
        ...

    async def toolkit_change(self, record_id: str) -> ToolkitChangeInfo:
        """One change with each entry's diff (toolkit.change)."""
        ...

    async def restore_toolkit(self, record_id: str, key: str) -> ToolkitInfo:
        """The entry's value after the change, back in every connected folder (toolkit.restore)."""
        ...

    async def undo_toolkit(self, record_id: str) -> ToolkitUndoResult:
        """The values before the change, back where nothing changed them since (toolkit.undo)."""
        ...

    async def clear_toolkit_history(self) -> ToolkitInfo:
        """The history forgotten; it starts again from the present set (toolkit.clearHistory)."""
        ...
