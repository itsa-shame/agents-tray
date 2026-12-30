"""Folder mappings (docs/remote-agents/ui.md; the Windows client's Common/Shell/AgentActions.Folders.cs): a launch on a
server in a folder without a copy there asks the review first (the review window), maps the folder with the answers,
then launches again; Settings › Machines maps a picked folder the same way, ends a mapping (keeping or deleting the
copy), saves its own patterns, resolves a conflict, syncs now. Failures are told in a dialog, a pattern the backend
refuses on the page.

The C# partial class is a base class here: FolderActions derives from MachineActions, AgentActions from it.
"""

from __future__ import annotations

import logging
from collections.abc import Awaitable, Callable, Sequence

from agents_toolkit.domain import sessions
from agents_toolkit.presentation.shell.agent_actions_machines import MachineActions
from agents_toolkit.protocol.models import (
    FolderMapOutcomeRefused,
    FolderMapOutcomeReview,
    FolderResolution,
    FolderReview,
    FolderState,
    LaunchOutcome,
    LaunchOutcomeFailed,
    LaunchOutcomeFolderNotMapped,
    LaunchRequest,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode

_log = logging.getLogger(__name__)


class FolderActions(MachineActions):
    async def map_folder(self, machine_id: str) -> None:
        """A folder picked here, its review in the review window, then the mapping with the answers."""
        folder = await self.pick_folder()
        if folder is None:
            return
        texts = self._texts
        try:
            outcome = await self._backend.folders.map(machine_id, folder, None)
            if not isinstance(outcome, FolderMapOutcomeReview):
                return
            answers = await self.review_folder(outcome.folder, False)
            if answers is None:
                return
            mapped = await self._backend.folders.map(machine_id, folder, answers)
            if isinstance(mapped, FolderMapOutcomeRefused):
                await self.info(texts.action_error, texts.refusal_text(mapped.reason, mapped.detail))
        except BackendError as error:
            _log.exception("folders: could not map %s to %s", folder, machine_id)
            await self.info(texts.action_error, error.message)

    async def unmap_folder(self, folder: FolderState) -> None:
        """After a question: the copy deleted (the danger button) or kept; the local folder stays either way."""
        texts = self._texts
        name = sessions.folder_name_of(folder.local_folder)
        with self._host.hold_open():
            choice = await self._dialogs.choose(
                self._host.dialog_owner(),
                texts.format_with(texts.unmap_title, name),
                texts.cancel,
                texts.unmap_delete_copy,
                (texts.unmap_keep_copy,),
                texts.format_with(texts.unmap_text, self.name_of_machine(folder.machine_id)),
            )
        delete = choice == texts.unmap_delete_copy
        if not delete and choice != texts.unmap_keep_copy:
            return
        await self._folder_call(
            lambda: self._backend.folders.unmap(folder.machine_id, folder.local_folder, delete), folder
        )

    async def set_folder_ignores(self, folder: FolderState, ignores: Sequence[str]) -> str | None:
        """The mapping's own patterns replaced; the error text, or None when they were saved."""
        texts = self._texts
        try:
            await self._backend.folders.set_ignores(folder.machine_id, folder.local_folder, tuple(ignores))
            return None
        except BackendError as error:
            if error.code == BackendErrorCode.INVALID_ARGUMENT:
                return texts.format_with(texts.ignore_invalid, error.message)
            _log.exception("folders: could not save the patterns of %s", folder.local_folder)
            return f"{texts.action_error}: {error.message}"

    async def resolve_folder(self, folder: FolderState, resolution: FolderResolution) -> None:
        await self._folder_call(
            lambda: self._backend.folders.resolve(folder.machine_id, folder.local_folder, resolution), folder
        )

    async def exchange_folder(self, folder: FolderState) -> None:
        await self._folder_call(lambda: self._backend.folders.exchange(folder.machine_id, folder.local_folder), folder)

    async def _map_then_launch(self, request: LaunchRequest, review: FolderReview) -> LaunchOutcome | None:
        """A launch on a server whose folder has no copy there yet (folderNotMapped): the review, then the mapping with
        its answers, then the launch again; None when the review was cancelled (nothing starts, nothing to tell)."""
        answers = await self.review_folder(review, True)
        # Cancelled while the review was open: no mapping, no launch.
        if answers is None or self._is_cancelled(request):
            return None
        texts = self._texts
        mapped = await self._backend.folders.map(review.machine_id, review.local_folder, answers)
        if isinstance(mapped, FolderMapOutcomeRefused):
            _log.warning("launch: %s was not mapped: %s %s", review.local_folder, mapped.reason.value, mapped.detail)
            refusal = texts.refusal_text(mapped.reason, mapped.detail)
            return LaunchOutcomeFailed(error=texts.format_with(texts.folder_map_refused, refusal))
        if self._is_cancelled(request):
            # Cancelled while the mapping was made: its first copy has just begun and goes with it (what was copied
            # stays on the server).
            await self._backend.folders.unmap(review.machine_id, review.local_folder, False)
            return None
        again = await self._backend.launch.launch(request)
        if isinstance(again, LaunchOutcomeFolderNotMapped):
            _log.warning("launch: %s was answered with a review again", review.local_folder)
            return LaunchOutcomeFailed(error=texts.format_with(texts.folder_map_refused, review.local_folder))
        return again

    async def _folder_call(self, call: Callable[[], Awaitable[object]], folder: FolderState) -> None:
        try:
            await call()
        except BackendError as error:
            _log.exception("folders: a call about %s on %s failed", folder.local_folder, folder.machine_id)
            await self.info(self._texts.action_error, error.message)
