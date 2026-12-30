"""The shared part of AgentActions: the backend, the card host, the dialogs, and how a call's outcome or failure is
told to the user (the constructor and the private members of UI/Common/Shell/AgentActions.cs).

C#'s partial class is split by subject: this core, the Installations page's actions (agent_actions_versions.py,
AgentActions.Versions.cs), the machines' (agent_actions_machines.py, AgentActions.Machines.cs), the folders'
(agent_actions_folders.py, AgentActions.Folders.cs) and the card's, the tray's and the settings' actions
(agent_actions.py, AgentActions.cs), each a base of the next.
"""

from __future__ import annotations

import dataclasses
import logging
import uuid
from collections.abc import Awaitable, Callable, Sequence

from agents_toolkit.domain import accounts, agents
from agents_toolkit.events import Event
from agents_toolkit.presentation.shell.ports import CardHost, Dialogs, PlatformActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.presentation.texts import Texts, state_texts
from agents_toolkit.protocol.backend import BackendState, RemoteBackend
from agents_toolkit.protocol.models import (
    Account,
    AccountsChange,
    AgentKind,
    FolderAnswers,
    FolderReview,
    LaunchAppsSnapshot,
    LaunchOutcome,
    LaunchOutcomeAccessNotGiven,
    LaunchOutcomeAgentNotFound,
    LaunchOutcomeAppMissing,
    LaunchOutcomeCliMissing,
    LaunchOutcomeFailed,
    LaunchOutcomeFolderMissing,
    LaunchOutcomeFolderNotMapped,
    LaunchOutcomeHelperMissing,
    LaunchOutcomeStarted,
    LaunchRequest,
    Machine,
    MachineProgress,
    ServerAccessAnswer,
    ServerAccessOffer,
    is_local_machine,
)
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

OK_BUTTON = "OK"
"""The alert's only button (not translated, as in the MAUI client)."""

PLACEHOLDER_PREFIX = "client-"
"""The ids the client gives its own pending launches (a server's launch.launch call), unlike the backend's hex ids."""


def every_agent() -> Sequence[AgentKind]:
    """InstalledAgents' default: until the card's first snapshot, every agent counts as installed."""
    return agents.ALL


async def _no_answer(_offer: ServerAccessOffer) -> ServerAccessAnswer | None:
    """Until the controller sets the question's window: nothing starts."""
    return None


async def _no_review(_review: FolderReview, _for_launch: bool) -> FolderAnswers | None:
    """Until the controller sets the review window: nothing is mapped."""
    return None


async def _outcome_of(launch: Awaitable[LaunchOutcome | None]) -> LaunchOutcome | None:
    """The call's outcome (None: a review was cancelled); a call that failed is a failed launch (logged here)."""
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
        self._cancelled_calls: set[str] = set()
        """The server calls the card gave up while they waited (their call ids), until they return."""
        self.open_method_settings: Callable[[], None] = lambda: None
        """Opens Settings › Launch › Method (the controller sets it)."""
        self.copy_text: Callable[[str], None] = lambda _: None
        """Puts a text on the clipboard (the controller sets it)."""
        self.copy_secret: Callable[[str], bool] = lambda _: False
        """The same for a token, kept out of the clipboard's history where the desktop knows how; False without a
        clipboard (the controller sets it)."""
        self.launch_started = Event[str]()
        """An agent's launch started: its id, until `launch.settled` names it (or `launch_call_returned`, for an id the
        client gave a call of its own)."""
        self.launch_call_returned = Event[str]()
        """A server's launch call returned (it waits for its folder's first pass): the id the client marked it with
        before the call, settled now."""
        self.launch_waiting = Event[tuple[str, LaunchRequest]]()
        """A launch on a server is on its way (its placeholder id until the call returns, and the request): the card
        shows its folder's first pass on the tile meanwhile."""
        self.review_folder: Callable[[FolderReview, bool], Awaitable[FolderAnswers | None]] = _no_review
        """Shows a review in its window and waits for the answers; None when it was cancelled (the controller sets it).
        The flag: a launch waits for it ("Copy and start")."""
        self.ask_access: Callable[[ServerAccessOffer], Awaitable[ServerAccessAnswer | None]] = _no_answer
        """Asks what a server may have of this computer's before an agent starts there; None when it was cancelled (the
        controller sets it)."""
        self.name_of_machine: Callable[[str | None], str] = lambda machine_id: machine_id or ""
        """A machine's name by its id, as the machines list has it (the controller sets it); the id while unknown."""
        self.open_add_machine_window: Callable[[], None] = lambda: None
        """Opens the Add machine window (the controller sets it)."""
        self.open_add_subscription_window: Callable[[AgentKind, str | None], None] = lambda _agent, _machine: None
        """Opens the Add subscription window for an agent, a machine chosen first (the controller sets it)."""
        self.open_clean_window: Callable[[Machine], None] = lambda _machine: None
        """Opens the Clean window of a stored server (the controller sets it)."""
        self._machine_progress = Event[MachineProgress]()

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
        outcome = await _outcome_of(launch)
        return outcome is not None and await self._tell_outcome(outcome, error_title)

    async def _tell_outcome(self, outcome: LaunchOutcome, error_title: str) -> bool:
        """Tells why a terminal did not open; True when it did."""
        texts = self._texts
        match outcome:
            case LaunchOutcomeStarted():
                return True
            case LaunchOutcomeAgentNotFound(agent=agent, command=command):
                await self.info(texts.format_with(texts.agent_not_found, agents.display_name(agent)), command)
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
            case LaunchOutcomeAccessNotGiven(offer=offer):
                # From a call that asks nothing: the server is named.
                await self.info(error_title, self.name_of_machine(offer.machine_id))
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

    async def _apply(self, change: Callable[[], Awaitable[AccountsChange]]) -> bool:
        """A change to the subscriptions: a rule's refusal or a failed save is told in a dialog (and answers False)."""
        try:
            result = await change()
            if result.error is not None:
                await self.info(self._texts.error_text(result.error))
                return False
            return True
        except BackendError as error:
            _log.exception("accounts: could not save")
            await self.info(self._texts.action_error, error.message)
            return False

    def _launch(self, request: LaunchRequest) -> None:
        spawn(self._launch_watched(request), _log, "launch")

    async def _launch_watched(self, request: LaunchRequest) -> None:
        """A launch here; on a server "New agent" is busy while the call waits (a placeholder id, settled when it
        returns; the card shows the folder's first pass on the tile), and a folder without a copy there is reviewed
        first (the review window), mapped with the answers, then launched again once."""
        if is_local_machine(request.machine_id):
            await self._watch_launch(self._backend.launch.launch(request))
            return
        placeholder = f"{PLACEHOLDER_PREFIX}{uuid.uuid4().hex}"
        # The call's id is the placeholder's, so the card's cancel names the call that waits on the server.
        request = dataclasses.replace(request, call_id=placeholder)
        self.launch_started.emit(placeholder)
        self.launch_waiting.emit((placeholder, request))
        await self._watch_launch(self._launch_mapping_first(request), placeholder)

    def cancel_launches(self, ids: Sequence[str]) -> None:
        """Gives up the launches the card waits on: a server's call that waits (its call id) or a launch whose agent
        has not opened (its id)."""
        for launch_id in ids:
            self._cancelled_calls.add(launch_id)
            spawn(self._cancel_launch(launch_id), _log, "cancel a launch")

    async def _cancel_launch(self, launch_id: str) -> None:
        """One launch given up; the backend may not know it any more (it opened meanwhile), which needs no word."""
        try:
            cancelled = await self._backend.launch.cancel(launch_id)
            _log.info("launch: %s %s", launch_id, "cancelled" if cancelled else "not waiting any more")
        except BackendError:
            _log.exception("launch: %s could not be cancelled", launch_id)

    def _is_cancelled(self, request: LaunchRequest) -> bool:
        return request.call_id is not None and request.call_id in self._cancelled_calls

    async def _launch_mapping_first(self, request: LaunchRequest) -> LaunchOutcome | None:
        """The launch, once more after the folder was reviewed and mapped, and once more with what the server may have;
        None when one of the two was cancelled."""
        outcome: LaunchOutcome | None = await self._backend.launch.launch(request)
        if isinstance(outcome, LaunchOutcomeFolderNotMapped):
            outcome = await self._map_then_launch(request, outcome.review)
        if isinstance(outcome, LaunchOutcomeAccessNotGiven):
            return await self._give_then_launch(request, outcome.offer)
        return outcome

    async def _give_then_launch(self, request: LaunchRequest, offer: ServerAccessOffer) -> LaunchOutcome | None:
        """A launch on a server the user was not asked about yet (accessNotGiven): the question, then the launch again
        with the answer; None when it was cancelled (nothing starts, nothing to tell)."""
        answer = await self.ask_access(offer)
        # Cancelled while the question was open: no launch.
        if answer is None or self._is_cancelled(request):
            return None
        return await self._backend.launch.launch(dataclasses.replace(request, access=answer))

    async def pick_folder(self) -> str | None:
        """Lets the user pick a folder; None when cancelled (agent_actions)."""
        raise NotImplementedError

    async def _map_then_launch(self, request: LaunchRequest, review: FolderReview) -> LaunchOutcome | None:
        """The review, the mapping with its answers, the launch again (agent_actions_folders)."""
        raise NotImplementedError

    async def _watch_launch(self, launch: Awaitable[LaunchOutcome | None], placeholder: str | None = None) -> None:
        """An agent's launch (launch.launch, sessions.attach); one that started is told by its id ("New agent" looks
        busy until it settles), one that did not is told why, a cancelled review not at all. `placeholder`: the id the
        client marked the call with, settled once it returns (after the started launch's own id is told, so "New agent"
        stays busy)."""
        try:
            outcome = await _outcome_of(launch)
            if placeholder is not None and placeholder in self._cancelled_calls:
                # Cancelled while it answered: a terminal it opened runs nothing once its launch is cancelled too.
                if isinstance(outcome, LaunchOutcomeStarted) and outcome.launch_id is not None:
                    await self._cancel_launch(outcome.launch_id)
                return
            if isinstance(outcome, LaunchOutcomeStarted) and outcome.launch_id is not None:
                self.launch_started.emit(outcome.launch_id)
        finally:
            if placeholder is not None:
                self._cancelled_calls.discard(placeholder)
                self.launch_call_returned.emit(placeholder)
        if outcome is not None:
            await self._tell_outcome(outcome, self._texts.launch_error)

    def _default_account(self, agent: AgentKind) -> Account:
        """The subscription a request for the agent carries: its default one (a server's, maybe)."""
        state = self._state.accounts
        return accounts.default_for(state, agent) if agents.has_subscriptions(agent) else accounts.default(state)
