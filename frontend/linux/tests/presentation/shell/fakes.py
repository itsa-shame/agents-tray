"""Fakes for the shell's tests: the backend's areas over a scripted caller, the dialogs, the card host and the platform
(what TrayController hands AgentActions in the MAUI client)."""

from __future__ import annotations

import asyncio
import contextlib
import dataclasses
from collections.abc import Callable, Generator, Mapping, Sequence
from dataclasses import dataclass
from datetime import UTC, datetime
from typing import cast

from agents_toolkit.domain import accounts, config
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.events import Event, Signal
from agents_toolkit.presentation.card.models import AccountRow, RecentRow, SessionRow
from agents_toolkit.presentation.shell.agent_actions import AgentActions
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import Codec, from_json, obj
from agents_toolkit.protocol.backend import BackendState, RemoteBackend
from agents_toolkit.protocol.models import (
    Account,
    AccountsChange,
    AccountsState,
    AgentKind,
    AgentVersionPref,
    AppConfig,
    BackendInfo,
    BackendWelcome,
    BrowserInventory,
    FoldersChange,
    HelperSilence,
    Language,
    LaunchOutcomeStarted,
    LaunchRequest,
    LaunchSettled,
    MachineProgress,
    MachinesChange,
    NewBrowserProfile,
    PublishedState,
    ScriptFailure,
    SessionFocusOutcome,
    SessionStopOutcomeStopped,
    UntypedPrompt,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode

NOW = datetime(2026, 1, 2, 3, 4, 5, tzinfo=UTC)
HOME = "/home/user"
CARD = "card window"
SETTINGS = "settings window"

WORK = Account(id="work", name="Work", is_main=False, created_at=NOW, agent=AgentKind.CLAUDE)
TEAM = Account(id="team", name="Team", is_main=False, created_at=NOW, agent=AgentKind.CODEX)

type Params = Mapping[str, object]
type Answer = Callable[[Params], object]


def make_config(
    *,
    language: Language = Language.EN,
    default_agent: AgentKind = AgentKind.CLAUDE,
    pinned_folder: str | None = None,
    last_folder: str | None = None,
    versions: Mapping[AgentKind, AgentVersionPref] | None = None,
) -> AppConfig:
    """The defaults in HOME with these changes."""
    base = config.defaults(HOME)
    return dataclasses.replace(
        base,
        language=language,
        default_agent=default_agent,
        pinned_folder=pinned_folder,
        last_folder=last_folder,
        versions=versions if versions is not None else base.versions,
    )


def make_accounts(default_id: str = accounts.MAIN_ID, codex_default_id: str = accounts.CODEX_MAIN_ID) -> AccountsState:
    """Every agent's main subscription, Claude's "Work" and Codex's "Team"."""
    initial = accounts.initial(NOW)
    return dataclasses.replace(
        initial,
        accounts=(*initial.accounts, WORK, TEAM),
        default_account_id=default_id,
        default_codex_account_id=codex_default_id,
    )


def raises(message: str, code: BackendErrorCode = BackendErrorCode.FAILED) -> Answer:
    """An answer that fails the call."""

    def answer(_: Params) -> object:
        raise BackendError(code, message)

    return answer


def returns(value: object) -> Answer:
    return lambda _: value


class ScriptedBackend(RemoteBackend):
    """RemoteBackend's areas over a caller that records each call and answers from `answers` (by method), else with
    a default: a started launch (or attach), an accepted change of the subscriptions, no folder mappings, nothing for a
    setting."""

    def __init__(self, app_config: AppConfig | None = None, accounts_state: AccountsState | None = None) -> None:
        published = PublishedState(
            config=app_config if app_config is not None else make_config(),
            accounts=accounts_state if accounts_state is not None else make_accounts(),
        )
        info = BackendInfo(data_dir=HOME + "/.local/share/AgentsToolkit", saves_changes=True)
        self.state = BackendState(BackendWelcome(protocol=api.VERSION, info=info, state=published))
        self.script_failed = Event[ScriptFailure]()
        self.helper_silent = Event[HelperSilence]()
        self.launch_settled = Event[LaunchSettled]()
        self.prompt_not_typed = Event[UntypedPrompt]()
        self.machines_progress = Event[MachineProgress]()
        self.machines_changed = Event[MachinesChange]()
        self.folders_changed = Event[FoldersChange]()
        self.reconnected = Signal()
        self.calls: list[tuple[str, Params]] = []
        self.answers: dict[str, Answer] = {}
        self.machines = api.MachinesApi(self._call)
        self.sessions = api.SessionsApi(self._call)
        self.subscriptions = api.SubscriptionsApi(self._call)
        self.settings = api.SettingsApi(self._call)
        self.installations = api.InstallationsApi(self._call)
        self.launch = api.LaunchApi(self._call)
        self.folders = api.FoldersApi(self._call)
        self.browsers = api.BrowsersApi(self._call)

    def publish_accounts(self, state: AccountsState) -> None:
        """The backend's state.changed after a change of the subscriptions."""
        self.state.publish(PublishedState(config=self.state.config, accounts=state))

    def methods(self) -> list[str]:
        return [method for method, _ in self.calls]

    def params_of(self, method: str) -> list[Params]:
        return [params for called, params in self.calls if called == method]

    def launched(self) -> list[LaunchRequest]:
        return [from_json(obj(LaunchRequest), params["request"]) for params in self.params_of(api.LAUNCH_LAUNCH)]

    async def _call[T](self, method: str, params: Mapping[str, object] | None, result: Codec[T]) -> T:
        sent: Params = params if params is not None else {}
        self.calls.append((method, sent))
        await asyncio.sleep(0)
        answer = self.answers.get(method)
        return cast(T, answer(sent) if answer is not None else self._default(method))

    def _default(self, method: str) -> object:
        if method == api.SESSIONS_ATTACH or (method.startswith("launch.") and method != api.LAUNCH_AUTOMATIC_TERMINAL):
            return LaunchOutcomeStarted()
        if method.startswith("subscriptions.") and method != api.SUBSCRIPTIONS_DELETE_FOLDER:
            return AccountsChange(value=self.state.accounts)
        if method == api.SESSIONS_STOP:
            return SessionStopOutcomeStopped(ended=1, started=1)
        if method == api.SESSIONS_FOCUS:
            return SessionFocusOutcome(handled=False)
        if method == api.FOLDERS_LIST:
            return ()
        if method == api.BROWSERS_LIST:
            return BrowserInventory()
        if method == api.BROWSERS_OPEN:
            return LaunchOutcomeStarted()
        if method == api.BROWSERS_CREATE:
            return NewBrowserProfile(outcome=LaunchOutcomeStarted())
        return None


@dataclass(frozen=True, slots=True)
class Alert:
    owner: object
    title: str
    message: str
    cancel: str
    held: bool


@dataclass(frozen=True, slots=True)
class Question:
    """A confirmation (destruction and buttons empty) or a choice (accept empty)."""

    owner: object
    title: str
    message: str
    accept: str
    cancel: str
    destruction: str | None = None
    buttons: tuple[str, ...] = ()
    held: bool = False


class FakeHost:
    """The card: dialogs go to CARD, pickers to `picker_owner`; `holding` counts the open holds."""

    def __init__(self, picker_owner: object | None = SETTINGS) -> None:
        self._picker_owner = picker_owner
        self.holding = 0
        self.holds = 0

    @property
    def picker_owner(self) -> object | None:
        return self._picker_owner

    def dialog_owner(self) -> object:
        return CARD

    @contextlib.contextmanager
    def hold_open(self) -> Generator[None]:
        self.holds += 1
        self.holding += 1
        try:
            yield
        finally:
            self.holding -= 1


class FakeDialogs:
    """Records each dialog (and whether the card was held open meanwhile) and answers with `confirm_answer` and
    `choose_answer`."""

    def __init__(self, host: FakeHost) -> None:
        self._host = host
        self.alerts: list[Alert] = []
        self.questions: list[Question] = []
        self.confirm_answer = True
        self.choose_answer: str | None = None

    def told(self) -> list[tuple[str, str]]:
        return [(alert.title, alert.message) for alert in self.alerts]

    async def alert(self, owner: object, title: str, message: str, cancel: str) -> None:
        self.alerts.append(Alert(owner, title, message, cancel, self._host.holding > 0))

    async def confirm(self, owner: object, title: str, message: str, accept: str, cancel: str) -> bool:
        self.questions.append(Question(owner, title, message, accept, cancel, held=self._host.holding > 0))
        return self.confirm_answer

    async def choose(
        self,
        owner: object,
        title: str,
        cancel: str,
        destruction: str | None,
        buttons: Sequence[str],
        message: str = "",
    ) -> str | None:
        self.questions.append(
            Question(owner, title, message, "", cancel, destruction, tuple(buttons), held=self._host.holding > 0)
        )
        return self.choose_answer


class FakePlatform:
    def __init__(self, host: FakeHost) -> None:
        self._host = host
        self.focus_answer: bool | Exception = True
        self.focused: list[int] = []
        self.pick_answer: str | None = None
        self.picks: list[tuple[object | None, str, bool]] = []
        self.chord: KeyChord | None = None
        self.cancelled = 0
        self.file_answer: str | None = None
        self.file_picks: list[tuple[object | None, bool]] = []

    async def focus_session(self, pid: int) -> bool:
        self.focused.append(pid)
        if isinstance(self.focus_answer, Exception):
            raise self.focus_answer
        return self.focus_answer

    async def pick_folder(self, owner: object | None, initial: str) -> str | None:
        self.picks.append((owner, initial, self._host.holding > 0))
        return self.pick_answer

    async def pick_file(self, owner: object | None) -> str | None:
        self.file_picks.append((owner, self._host.holding > 0))
        return self.file_answer

    async def record_hotkey(self) -> KeyChord | None:
        return self.chord

    def cancel_hotkey_recording(self) -> None:
        self.cancelled += 1


@dataclass(frozen=True, slots=True)
class Shell:
    backend: ScriptedBackend
    host: FakeHost
    dialogs: FakeDialogs
    platform: FakePlatform
    actions: AgentActions


def make_shell(
    app_config: AppConfig | None = None,
    accounts_state: AccountsState | None = None,
    installed: Sequence[AgentKind] | None = None,
    picker_owner: object | None = SETTINGS,
) -> Shell:
    """AgentActions over the fakes; `installed` None = C#'s default (every agent)."""
    backend = ScriptedBackend(app_config, accounts_state)
    host = FakeHost(picker_owner)
    dialogs = FakeDialogs(host)
    platform = FakePlatform(host)
    actions = (
        AgentActions(platform, backend, host, dialogs)
        if installed is None
        else AgentActions(platform, backend, host, dialogs, lambda: installed)
    )
    return Shell(backend, host, dialogs, platform, actions)


async def settle() -> None:
    """Runs every task the actions spawned, and what those spawned, to its end (a failure fails the test)."""
    current = asyncio.current_task()
    while pending := [task for task in asyncio.all_tasks() if task is not current and not task.done()]:
        await asyncio.gather(*pending)


def tile(
    account_id: str, agent: AgentKind = AgentKind.CLAUDE, name: str = "Work", has_folder: bool = False
) -> AccountRow:
    return AccountRow(
        id=account_id,
        name=name,
        plan="",
        is_default=False,
        can_remove=True,
        limits=(),
        no_data_text=None,
        updated_text="",
        agent=agent,
        has_folder=has_folder,
    )


def session_row(title: str = "Fix the build") -> SessionRow:
    return SessionRow(
        pid=4242,
        proc_start=17,
        started_at=NOW,
        session_id="11111111-2222-4333-8444-555555555555",
        title=title,
        details="",
        working=False,
        has_percent=False,
        percent=0.0,
        percent_text="",
        warn=False,
        cwd=HOME + "/site",
    )


def recent_row(agent: AgentKind, account_id: str | None) -> RecentRow:
    return RecentRow(
        session_id="22222222-3333-4444-8555-666666666666",
        title="Old session",
        details="",
        cwd=HOME + "/site",
        agent=agent,
        account_id=account_id,
        last_activity=NOW,
    )
