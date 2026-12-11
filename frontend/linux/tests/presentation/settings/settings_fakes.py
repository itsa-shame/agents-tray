"""SettingsActions in memory, the backend's state and the card's tiles, for the settings' view model tests.

Every coroutine of the fake takes a turn of the loop before it answers, as a call to the backend does; a test lets the
answers arrive with `settle()`.
"""

from __future__ import annotations

import asyncio
import dataclasses
from collections.abc import Callable, Coroutine, Sequence
from dataclasses import dataclass, field
from typing import Any

from agents_tray.domain import config as config_rules
from agents_tray.domain import installations
from agents_tray.domain.hotkeys import KeyChord
from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings.page_ids import TerminalSetting
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol.models import (
    AccountsState,
    AgentFeed,
    AgentInstall,
    AgentKind,
    AppConfig,
    BackendInfo,
    HelperInstallOutcome,
    InstallMethod,
    Language,
    LaunchAppsSnapshot,
    LaunchHelperState,
    SeedItem,
    ServerSettings,
    SettingsDraft,
    SwitchBlock,
    SwitchPlan,
    SwitchPlanUnsupported,
    VersionChoices,
    VersionsSnapshot,
)
from agents_tray.protocol.rpc import BackendError, BackendErrorCode

HOME = "/home/user"
DATA_DIR = "/home/user/.local/share/AgentsTray"


async def settle() -> None:
    """Lets every pending answer of the fake arrive (and what it starts in turn)."""
    for _ in range(20):
        await asyncio.sleep(0)


def run(scenario: Callable[[], Coroutine[Any, Any, None]]) -> None:
    """Runs an async test body on a fresh loop."""
    asyncio.run(scenario())


ACCOUNTS = AccountsState(
    accounts=(), default_account_id="main", default_codex_account_id="codex", default_antigravity_account_id=""
)
INFO = BackendInfo(data_dir=DATA_DIR, saves_changes=True)
UNKNOWN_PLAN = SwitchPlanUnsupported(reason=SwitchBlock.UNKNOWN_INSTALL)


@dataclass(frozen=True, slots=True)
class State:
    """The backend's published state as the settings read it (card.settings_port.PublishedState)."""

    config: AppConfig
    accounts: AccountsState = ACCOUNTS
    info: BackendInfo = INFO
    servers: tuple[ServerSettings, ...] = ()


def saved_config(**changes: object) -> AppConfig:
    return dataclasses.replace(config_rules.defaults(HOME), **changes)


def tile(
    account_id: str,
    name: str,
    agent: AgentKind = AgentKind.CLAUDE,
    *,
    is_default: bool = False,
    can_remove: bool = True,
    plan_name: str = "",
) -> AccountRow:
    return AccountRow(
        id=account_id,
        name=name,
        plan=plan_name,
        is_default=is_default,
        can_remove=can_remove,
        limits=(),
        no_data_text=None,
        updated_text="",
        agent=agent,
        plan_name=plan_name,
    )


MAIN = tile("main", "Main", is_default=True, can_remove=False, plan_name="Max 5x")
WORK = tile("work", "Work", plan_name="Pro")
CODEX = tile("codex", "Main", AgentKind.CODEX, can_remove=False, plan_name="Plus")


def _unknown_plan(_install: AgentInstall, _version: str) -> SwitchPlan:
    return UNKNOWN_PLAN


@dataclass
class FakeSettingsActions:
    """Records what the settings ask and answers with the values set on it."""

    calls: list[tuple[str, tuple[object, ...]]] = field(default_factory=list[tuple[str, tuple[object, ...]]])
    applied: list[SettingsDraft] = field(default_factory=list[SettingsDraft])
    folder: str | None = None
    rename_error: str | None = None
    add_error: str | None = None
    seeds: tuple[SeedItem, ...] = ()
    terminal: str = "kitty"
    snapshot: VersionsSnapshot = installations.EMPTY_SNAPSHOT
    feeds: dict[AgentKind, AgentFeed] = field(default_factory=dict[AgentKind, AgentFeed])
    feed_error: str | None = None
    switch_plan: Callable[[AgentInstall, str], SwitchPlan] = _unknown_plan
    methods: dict[AgentKind, tuple[InstallMethod, ...]] = field(
        default_factory=dict[AgentKind, tuple[InstallMethod, ...]]
    )
    install_plan: SwitchPlan = UNKNOWN_PLAN
    uninstall_plan: SwitchPlan = UNKNOWN_PLAN
    scans: int = 0
    apps: LaunchAppsSnapshot = field(default_factory=lambda: LaunchAppsSnapshot(apps=(), system_id="linux-terminal"))
    helper_outcome: HelperInstallOutcome = field(
        default_factory=lambda: HelperInstallOutcome(state=LaunchHelperState.INSTALLED, restart_needed=True)
    )
    _chord: asyncio.Future[KeyChord | None] | None = None

    def named(self, name: str) -> list[tuple[object, ...]]:
        """The arguments of each call of `name`, in order."""
        return [arguments for called, arguments in self.calls if called == name]

    def press(self, chord: KeyChord | None) -> None:
        """The key combination a recording waits for."""
        assert self._chord is not None, "nothing is recording"
        self._chord.set_result(chord)
        self._chord = None

    @property
    def recording(self) -> bool:
        return self._chord is not None

    def apply_settings(self, draft: SettingsDraft) -> None:
        self.applied.append(draft)

    async def pick_folder(self) -> str | None:
        await asyncio.sleep(0)
        return self.folder

    async def rename_account(self, account_id: str, name: str) -> str | None:
        self.calls.append(("rename_account", (account_id, name)))
        await asyncio.sleep(0)
        return self.rename_error

    async def remove_account(self, row: AccountRow) -> None:
        self.calls.append(("remove_account", (row,)))
        await asyncio.sleep(0)

    async def add_account(self, name: str, token: str) -> str | None:
        self.calls.append(("add_account", (name, token)))
        await asyncio.sleep(0)
        return self.add_error

    async def seed_choices(self, agent: AgentKind) -> tuple[SeedItem, ...]:
        await asyncio.sleep(0)
        return self.seeds

    async def add_folder_account(self, agent: AgentKind, name: str, items: Sequence[SeedItem]) -> str | None:
        self.calls.append(("add_folder_account", (agent, name, tuple(items))))
        await asyncio.sleep(0)
        return self.add_error

    def open_setup_token(self) -> None:
        self.calls.append(("open_setup_token", ()))

    def sign_in(self, agent: AgentKind) -> None:
        self.calls.append(("sign_in", (agent,)))

    def open_data_folder(self) -> None:
        self.calls.append(("open_data_folder", ()))

    async def launch_apps(self, fresh: bool) -> LaunchAppsSnapshot:
        self.calls.append(("launch_apps", (fresh,)))
        await asyncio.sleep(0)
        return self.apps

    async def install_helper(self, app_id: str) -> HelperInstallOutcome:
        self.calls.append(("install_helper", (app_id,)))
        await asyncio.sleep(0)
        return self.helper_outcome

    async def automatic_terminal(self) -> str:
        self.calls.append(("automatic_terminal", ()))
        await asyncio.sleep(0)
        return self.terminal

    async def record_hotkey(self) -> KeyChord | None:
        self._chord = asyncio.get_running_loop().create_future()
        return await self._chord

    def cancel_hotkey_recording(self) -> None:
        self.calls.append(("cancel_hotkey_recording", ()))
        if self._chord is not None:
            self.press(None)

    async def scan_versions(self) -> VersionsSnapshot:
        self.scans += 1
        await asyncio.sleep(0)
        return self.snapshot

    async def version_feed(self, agent: AgentKind, refresh: bool) -> AgentFeed:
        self.calls.append(("version_feed", (agent, refresh)))
        await asyncio.sleep(0)
        if self.feed_error is not None:
            raise BackendError(BackendErrorCode.NETWORK, self.feed_error)
        return self.feeds[agent]

    async def cached_version_feed(self, agent: AgentKind) -> AgentFeed | None:
        await asyncio.sleep(0)
        return None

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        await asyncio.sleep(0)
        return self.switch_plan(install, version)

    def switch_version(self, install: AgentInstall, version: str) -> None:
        self.calls.append(("switch_version", (install, version)))

    def pin_version(self, agent: AgentKind, version: str) -> None:
        self.calls.append(("pin_version", (agent, version)))

    async def install_methods(self, agent: AgentKind) -> tuple[InstallMethod, ...]:
        await asyncio.sleep(0)
        return self.methods.get(agent, ())

    async def plan_install(self, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        await asyncio.sleep(0)
        return self.install_plan

    def install_agent(self, agent: AgentKind, method: InstallMethod) -> None:
        self.calls.append(("install_agent", (agent, method)))

    async def plan_uninstall(self, install: AgentInstall) -> SwitchPlan:
        await asyncio.sleep(0)
        return self.uninstall_plan

    async def uninstall(self, install: AgentInstall) -> None:
        self.calls.append(("uninstall", (install,)))
        await asyncio.sleep(0)

    async def apply_freezes(self, choices: VersionChoices) -> None:
        self.calls.append(("apply_freezes", (choices,)))
        await asyncio.sleep(0)


@dataclass
class Opened:
    """A settings view model with its fake actions and what `close` was asked."""

    view_model: SettingsViewModel
    actions: FakeSettingsActions
    closes: list[None]


def open_settings(
    actions: FakeSettingsActions | None = None,
    *,
    terminal: TerminalSetting = TerminalSetting.EMULATOR,
    show_hotkeys: bool = False,
    language: Language = Language.EN,
) -> Opened:
    """The settings as the Linux client makes them (no shortcuts page, a terminal emulator page) unless asked."""
    fake = actions if actions is not None else FakeSettingsActions()
    closes: list[None] = []
    view_model = SettingsViewModel(fake, texts_for(language), terminal, show_hotkeys, lambda: closes.append(None))
    return Opened(view_model, fake, closes)


def show(
    opened: Opened,
    config: AppConfig | None = None,
    tiles: Sequence[AccountRow] = (MAIN, WORK),
    installed: Sequence[AgentKind] = (AgentKind.CLAUDE,),
    signed_in: Sequence[AgentKind] = (),
) -> None:
    """The card hands the settings the backend's state and its tiles (CardSettings.apply)."""
    opened.view_model.apply(State(config if config is not None else saved_config()), tiles, installed, signed_in)
