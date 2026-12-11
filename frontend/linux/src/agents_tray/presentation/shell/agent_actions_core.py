"""The shared part of AgentActions: the backend, the card host, the dialogs, and how a call's outcome or failure is
told to the user (the constructor and the private members of UI/Common/Shell/AgentActions.cs).

C#'s partial class is split by subject: this core, the Installations page's actions (agent_actions_versions.py,
AgentActions.Versions.cs) and the card's, the tray's and the settings' actions (agent_actions.py, AgentActions.cs).
"""

from __future__ import annotations

import logging
import uuid
from collections.abc import Awaitable, Callable, Sequence

from agents_tray.domain import accounts, agents, folders
from agents_tray.events import Event
from agents_tray.presentation.shell.ports import CardHost, Dialogs, PlatformActions
from agents_tray.presentation.tasks import spawn
from agents_tray.presentation.texts import Texts, state_texts
from agents_tray.protocol.backend import BackendState, RemoteBackend
from agents_tray.protocol.models import (
    Account,
    AccountsChange,
    AgentKind,
    FolderMapOutcomeMapped,
    FolderMapOutcomeRefused,
    LaunchAppsSnapshot,
    LaunchOutcome,
    LaunchOutcomeAgentNotFound,
    LaunchOutcomeAppMissing,
    LaunchOutcomeClaudeNotFound,
    LaunchOutcomeCliMissing,
    LaunchOutcomeFailed,
    LaunchOutcomeFolderMissing,
    LaunchOutcomeFolderNotMapped,
    LaunchOutcomeHelperMissing,
    LaunchOutcomeStarted,
    LaunchRequest,
    is_local_machine,
)
from agents_tray.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

OK_BUTTON = "OK"
"""The alert's only button (not translated, as in the MAUI client)."""

PLACEHOLDER_PREFIX = "client-"
"""The ids the client gives its own pending launches (a server's launch.launch call), unlike the backend's hex ids."""


def every_agent() -> Sequence[AgentKind]:
    """InstalledAgents' default: until the card's first snapshot, every agent counts as installed."""
    return agents.ALL


async def _outcome_of(launch: Awaitable[LaunchOutcome]) -> LaunchOutcome:
    """The call's outcome; a call that failed is a failed launch (logged here)."""
    try:
        return await launch
    except BackendError as error:
        _log.exception("launch failed")
        return LaunchOutcomeFailed(error=error.message)


class AgentActionsCore:
    """What every action of AgentActions builds on. Failures are logged and told to the user; an action without a
    result starts its call and tells its outcome when it arrives."""

    def __init__(
        self,
        platform: PlatformActions,
        backend: RemoteBackend,
        host: CardHost,
        dialogs: Dialogs,
        installed_agents: Callable[[], Sequence[AgentKind]] = every_agent,
    ) -> None:
        """installed_agents: the installed agents, from the card's last snapshot (C#'s InstalledAgents)."""
        self._platform = platform
        self._backend = backend
        self._host = host
        self._dialogs = dialogs
        self._installed_agents = installed_agents
        self.open_method_settings: Callable[[], None] = lambda: None
        """Opens Settings › Launch › Method (the controller sets it)."""
        self.launch_started = Event[str]()
        """An agent's launch started: its id, until `launch.settled` names it (or `launch_call_returned`, for an id the
        client gave a call of its own)."""
        self.launch_call_returned = Event[str]()
        """A server's launch call returned (it waits for its folder's first pass): the id the client marked it with
        before the call, settled now."""

    @property
    def _state(self) -> BackendState:
        return self._backend.state

    @property
    def _texts(self) -> Texts:
        return state_texts(self._backend.state)

    async def info(self, title: str, message: str = "") -> None:
        """An alert over the card (or the active settings window), which stays open meanwhile."""
        with self._host.hold_open():
            await self._dialogs.alert(self._host.dialog_owner(), title, message, OK_BUTTON)

    async def _confirm(self, title: str, message: str, confirm: str) -> bool:
        with self._host.hold_open():
            return await self._dialogs.confirm(self._host.dialog_owner(), title, message, confirm, self._texts.cancel)

    async def _tell(self, launch: Awaitable[LaunchOutcome], error_title: str) -> bool:
        """Tells why a terminal did not open; True when it did."""
        return await self._tell_outcome(await _outcome_of(launch), error_title)

    async def _tell_outcome(self, outcome: LaunchOutcome, error_title: str) -> bool:
        """Tells why a terminal did not open; True when it did."""
        texts = self._texts
        match outcome:
            case LaunchOutcomeStarted():
                return True
            case LaunchOutcomeAgentNotFound(agent=agent, command=command):
                await self.info(texts.format_with(texts.agent_not_found, agents.display_name(agent)), command)
            case LaunchOutcomeClaudeNotFound():
                await self.info(texts.claude_not_found)
            case LaunchOutcomeFolderMissing(folder=folder):
                await self.info(error_title, folder)
            case LaunchOutcomeCliMissing(path=path):
                await self.info(error_title, path)
            case LaunchOutcomeAppMissing(app_id=app_id):
                await self._tell_app_missing(app_id)
            case LaunchOutcomeHelperMissing(name=name):
                await self._tell_method(texts.format_with(texts.helper_missing_text, name))
            case LaunchOutcomeFailed(error=failure):
                await self.info(error_title, failure)
            case LaunchOutcomeFolderNotMapped(review=review):
                # Still not mapped after folders.map, or from a call that maps nothing: the folder is named.
                await self.info(error_title, review.local_folder)
        return False

    async def _tell_method(self, message: str) -> None:
        """A launch method gone, or an IDE without the plugin: said, with the way to the Method page."""
        texts = self._texts
        if await self._confirm(texts.launch_error, message, texts.open_method_settings):
            self.open_method_settings()

    async def _tell_app_missing(self, app_id: str) -> None:
        apps: LaunchAppsSnapshot | None = None
        try:
            apps = await self._backend.launch.apps(False)
        except BackendError:
            _log.exception("launch: the apps could not be read")
        texts = self._texts
        name = texts.app_name_in(apps, app_id) if apps is not None else app_id
        await self._tell_method(texts.format_with(texts.app_missing_text, name))

    def _change(self, change: Callable[[], Awaitable[None]]) -> None:
        """A change to the settings, started now; one that cannot be saved is told in a dialog."""
        spawn(self._try_change(change), _log, "settings: change")

    async def _try_change(self, change: Callable[[], Awaitable[None]]) -> bool:
        """A change to the settings; one that cannot be saved is told in a dialog (the backend logged it)."""
        try:
            await change()
            return True
        except BackendError as error:
            await self.info(self._texts.action_error, error.message)
            return False

    async def _apply(self, change: Callable[[], Awaitable[AccountsChange]]) -> None:
        """A change to the subscriptions: a rule's refusal or a failed save is told in a dialog."""
        try:
            result = await change()
            if result.error is not None:
                await self.info(self._texts.error_text(result.error))
        except BackendError as error:
            _log.exception("accounts: could not save")
            await self.info(self._texts.action_error, error.message)

    def _launch(self, request: LaunchRequest) -> None:
        spawn(self._launch_watched(request), _log, "launch")

    async def _launch_watched(self, request: LaunchRequest) -> None:
        """A launch here; on a server, its folder mapped first when it has no mapping there, and "New agent" busy while
        the call waits (a placeholder id, settled when it returns)."""
        if is_local_machine(request.machine_id):
            await self._watch_launch(self._backend.launch.launch(request))
            return
        placeholder = f"{PLACEHOLDER_PREFIX}{uuid.uuid4().hex}"
        self.launch_started.emit(placeholder)
        await self._watch_launch(self._launch_mapped(request), placeholder)

    async def _launch_mapped(self, request: LaunchRequest) -> LaunchOutcome:
        """launch.launch on a server: a folder without a mapping there yet (folderNotMapped) is mapped with its review's
        defaults, unattended, and launched once more (that call waits for the first pass). A refused mapping comes back
        as a failed launch, worded."""
        outcome = await self._backend.launch.launch(request)
        if not isinstance(outcome, LaunchOutcomeFolderNotMapped):
            return outcome
        review = outcome.review
        answers = folders.default_answers(review)
        mapped = await self._backend.folders.map(review.machine_id, review.local_folder, answers)
        if isinstance(mapped, FolderMapOutcomeMapped):
            _log.info("launch: %s mapped to %s, launching again", review.local_folder, mapped.folder.server_folder)
            return await self._backend.launch.launch(request)
        if isinstance(mapped, FolderMapOutcomeRefused):
            _log.warning("launch: %s was not mapped: %s %s", review.local_folder, mapped.reason.value, mapped.detail)
            texts = self._texts
            detail = mapped.detail or mapped.reason.value
            return LaunchOutcomeFailed(error=texts.format_with(texts.folder_map_refused, detail))
        _log.warning("launch: %s was answered with a review again", review.local_folder)
        return outcome

    async def _watch_launch(self, launch: Awaitable[LaunchOutcome], placeholder: str | None = None) -> None:
        """An agent's launch (launch.launch, sessions.attach); one that started is told by its id ("New agent" looks
        busy until it settles), one that did not is told why. `placeholder`: the id the client marked the call with,
        settled once it returns (after the started launch's own id is told, so "New agent" stays busy)."""
        try:
            outcome = await _outcome_of(launch)
            if isinstance(outcome, LaunchOutcomeStarted) and outcome.launch_id is not None:
                self.launch_started.emit(outcome.launch_id)
        finally:
            if placeholder is not None:
                self.launch_call_returned.emit(placeholder)
        await self._tell_outcome(outcome, self._texts.launch_error)

    def _default_account(self, agent: AgentKind) -> Account:
        """The subscription a request for the agent carries: its default one (a server's, maybe)."""
        state = self._state.accounts
        return accounts.default_for(state, agent) if agents.has_subscriptions(agent) else accounts.default(state)
