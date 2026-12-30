"""What the agent versions page is built from and what it shows (UI/Components/Settings/Models/FeedView.cs,
InstallLine.cs, InstallOption.cs, VersionChoice.cs, VersionsPageInput.cs, VersionsPageModel.cs, VersionsPageView.cs)."""

from __future__ import annotations

from collections.abc import Callable
from dataclasses import dataclass

from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentVersionPref,
    FreezeState,
    InstallMethod,
    SwitchPlan,
)


@dataclass(frozen=True, slots=True, kw_only=True)
class FeedView:
    """Where the agent's version list stands: fetched (with when), loading, or failed."""

    feed: AgentFeed | None
    loading: bool
    error: str | None


NO_FEED = FeedView(feed=None, loading=False, error=None)
"""FeedView.None."""


@dataclass(frozen=True, slots=True, kw_only=True)
class InstallLine:
    """A row of the installs table."""

    executable: str
    method: str
    version: str
    is_tray: bool
    is_on_path: bool
    is_selected: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class InstallOption:
    """A method the install select offers."""

    method: InstallMethod
    text: str


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionChoice:
    """A version the select offers."""

    version: str
    text: str


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionsPageInput:
    """What the versions page knows about the agent it shows, and what the user picked so far.

    draft_install: the install drafted to run (None = as saved). draft_freeze: the freeze drafted (None = as it is).
    switch_install: the row selected for a switch (None = the tray's install). target: the version picked in the
    select (None = the installed one). plan: how an install moves to a version, as the backend planned it; None while
    the plan is on its way (the page is built again when it arrives). install_methods: the methods an agent without
    installs can be installed with (None until the backend said), its own installer first. install_choice: the method
    picked in the install select (None = the first). install_plan: the command a method runs, or why it cannot; None
    while it is planned. uninstall_plan: what removing an install runs or removes.
    """

    agent: AgentKind
    installs: AgentInstalls
    freeze: FreezeState
    saved: AgentVersionPref
    draft_install: str | None
    draft_freeze: bool | None
    switch_install: str | None
    target: str | None
    feed: FeedView
    plan: Callable[[AgentInstall, str], SwitchPlan | None]
    t: Texts
    install_methods: tuple[InstallMethod, ...] | None = None
    install_choice: InstallMethod | None = None
    install_plan: Callable[[InstallMethod], SwitchPlan | None] | None = None
    uninstall_plan: Callable[[AgentInstall], SwitchPlan | None] | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionsPageView:
    """Everything the page shows besides its lists (a value, so an unchanged page raises nothing).

    can_install: the agent has no install and the picked method's tool is there: "Install…" can start. install_help:
    the line under the install select: the command the method runs, or why it cannot. can_uninstall: the selected
    install can be removed from here. uninstall_help: what "Uninstall…" does with it: the command, the files it
    removes, or why it cannot.
    """

    has_installs: bool
    feed_status: str
    is_feed_error: bool
    can_switch: bool
    switch_help: str
    show_still_updating: bool
    freeze_checked: bool
    can_freeze: bool
    freeze_help: str
    freeze_places: str
    updates_note: str
    drift_text: str
    switch_back_text: str
    keep_text: str
    can_switch_back: bool
    can_install: bool = False
    install_help: str = ""
    can_uninstall: bool = False
    uninstall_help: str = ""

    @property
    def has_switch_help(self) -> bool:
        return len(self.switch_help) > 0

    @property
    def has_install_help(self) -> bool:
        return len(self.install_help) > 0

    @property
    def has_uninstall_help(self) -> bool:
        return len(self.uninstall_help) > 0

    @property
    def has_feed_status(self) -> bool:
        return len(self.feed_status) > 0

    @property
    def has_updates_note(self) -> bool:
        return len(self.updates_note) > 0

    @property
    def has_drift(self) -> bool:
        return len(self.drift_text) > 0


EMPTY_VIEW = VersionsPageView(
    has_installs=False,
    feed_status="",
    is_feed_error=False,
    can_switch=False,
    switch_help="",
    show_still_updating=False,
    freeze_checked=False,
    can_freeze=False,
    freeze_help="",
    freeze_places="",
    updates_note="",
    drift_text="",
    switch_back_text="",
    keep_text="",
    can_switch_back=False,
)
"""VersionsPageView.Empty."""


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionsPageModel:
    """The page built: rows, the versions to pick from, the picked one, the rest. `install_options`: the methods an
    agent without installs can be installed with (empty while it has one); `install_method`: the method "Install…"
    runs (None while the agent has an install)."""

    lines: tuple[InstallLine, ...]
    choices: tuple[VersionChoice, ...]
    target: str | None
    tray: AgentInstall | None
    selected: AgentInstall | None
    view: VersionsPageView
    install_options: tuple[InstallOption, ...] = ()
    install_method: InstallMethod | None = None
