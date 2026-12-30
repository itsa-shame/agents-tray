"""The card's rows (UI/Components/Card/Models: AccountRow, LimitRow, LimitGroup, LimitLevel, RecentEntry, RecentRow,
SessionRow). C#'s ValueList (a list with value equality) is a tuple here."""

from __future__ import annotations

import enum
from dataclasses import dataclass, field
from datetime import UTC, datetime

from agents_toolkit.domain import agents
from agents_toolkit.presentation.tips.models import EMPTY_TIP, SessionTip
from agents_toolkit.protocol.models import (
    AgentKind,
    LaunchApp,
    LaunchRequest,
    LimitWindow,
    RecentSession,
    is_local_machine,
    subscription_key,
)

_SEPARATOR = " · "


class LimitLevel(enum.Enum):
    NORMAL = "normal"
    CAUTION = "caution"
    CRITICAL = "critical"


@dataclass(frozen=True, slots=True, kw_only=True)
class LimitRow:
    """A limit window of a subscription. group: its model pool (Antigravity), shown above the pool's first window.

    show_group: whether this row opens its group and shows the group's name.
    reset_short: the time until the reset alone ("1h 32m"), for a pool's narrow column; "reset" once reset, "" unknown.
    """

    label: str
    percent: float
    percent_text: str
    reset_text: str
    level: LimitLevel
    group: str | None = None
    window: LimitWindow = LimitWindow.FIVE_HOUR
    show_group: bool = False
    reset_short: str = ""

    @property
    def is_caution(self) -> bool:
        return self.level is LimitLevel.CAUTION

    @property
    def is_critical(self) -> bool:
        return self.level is LimitLevel.CRITICAL


@dataclass(frozen=True, slots=True)
class LimitGroup:
    """A model pool's windows (its name None when the agent has one pool) and its cell in the details' grid."""

    name: str | None
    rows: tuple[LimitRow, ...]
    column: int = 0
    grid_row: int = 0


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountRow:
    """A subscription of Claude, Codex or Antigravity: a tile of the card.

    is_default: its agent is the default agent (the tray menu's "New agent") and its subscription that agent's default.
    plan_name: the plan alone ("Max 5x", "Not signed in", "Plus"), without the agent `plan` may carry.
    config_name: the launch configuration a launch on this subscription uses ("" = none).
    config_tip: the tooltip's line naming the configuration ("Configuration: Plan"); "" without one.
    launch_app: the app a launch on this subscription opens (its own method, else the default, else the system's
    terminal): the tile's corner shows its icon; None until the apps are known, or when the chosen app is gone.
    launch_tip: the tooltip's line naming the launch method ("Starts in: Rider 2026.3"); "" while it is not known.
    machine_id: the machine of the subscription; None = this computer. Calls about it name it.
    machine_name: a server's name (the tile's machine mark, its tooltip, the launch line); "" for this computer.
    is_available: the machine can be reached now (this computer, or a connected server); a server's tile that is not is
    drawn faint and "New agent" waits for it (`unavailable_text` says why).
    unavailable_text: "build box is not connected: unreachable"; "" while it is available.
    machine_tip: "Runs on build box" in the tooltip; "" for this computer.
    sign_in_first: a server's main Codex or Antigravity subscription whose agent that server's scan does not list as
    signed in: "New agent" runs the agent's own sign-in there (Codex's device sign-in through ssh -t), since its browser
    sign-in cannot reach the server (card_rows.signs_in_first).
    """

    id: str
    name: str
    plan: str
    is_default: bool
    can_remove: bool
    limits: tuple[LimitRow, ...]
    no_data_text: str | None
    updated_text: str
    agent: AgentKind = AgentKind.CLAUDE
    plan_name: str = ""
    config_name: str = ""
    config_tip: str = ""
    launch_app: LaunchApp | None = None
    launch_tip: str = ""
    machine_id: str | None = None
    machine_name: str = ""
    is_available: bool = True
    unavailable_text: str = ""
    machine_tip: str = ""
    sign_in_first: bool = False
    has_folder: bool = False
    """A folder of its own (Account.has_folder): its removal asks about the folder."""
    is_master: bool = False
    """Its agent's master on its machine."""
    shared_memory: bool = True
    """Connected to the common memory (Account.shared_memory)."""
    shared_toolkit: bool = True
    """Connected to the shared toolkit (Account.shared_toolkit)."""

    @property
    def key(self) -> str:
        """The subscription across machines (its id on this computer): what the card keys the tile, its look, its
        selection and its launch method by."""
        return subscription_key(self.machine_id, self.id)

    @property
    def is_local(self) -> bool:
        return is_local_machine(self.machine_id)

    @property
    def is_server(self) -> bool:
        return not self.is_local

    @property
    def list_name(self) -> str:
        """The name the settings' lists show: a server's with its machine, "Main (build box)"."""
        return f"{self.name} ({self.machine_name})" if self.machine_name else self.name

    @property
    def has_config(self) -> bool:
        return bool(self.config_name)

    @property
    def launch_name(self) -> str:
        """What "New agent" starts with this tile selected: "Claude · Work" (· the configuration when there is one,
        · the server's name for a server's)."""
        tail = _SEPARATOR + self.config_name if self.has_config else ""
        machine = _SEPARATOR + self.machine_name if self.machine_name else ""
        return agents.display_name(self.agent) + _SEPARATOR + self.name + tail + machine

    @property
    def five_hour(self) -> LimitRow | None:
        return next((r for r in self.limits if r.group is None and r.window is LimitWindow.FIVE_HOUR), None)

    @property
    def weekly(self) -> LimitRow | None:
        return next((r for r in self.limits if r.group is None and r.window is LimitWindow.WEEKLY), None)

    @property
    def limit_groups(self) -> tuple[LimitGroup, ...]:
        """The windows by model pool, in order of first appearance, each with its place in a two-column grid."""
        order: list[str | None] = []
        rows: dict[str | None, list[LimitRow]] = {}
        for limit in self.limits:
            if limit.group not in rows:
                order.append(limit.group)
                rows[limit.group] = []
            rows[limit.group].append(limit)
        return tuple(
            LimitGroup(name, tuple(rows[name]), column=index % 2, grid_row=index // 2)
            for index, name in enumerate(order)
        )

    @property
    def has_pools(self) -> bool:
        """More than one named pool: the details show them as columns."""
        return any(limit.group is not None for limit in self.limits) and len(self.limit_groups) > 1

    @property
    def has_one_pool(self) -> bool:
        return not self.has_pools

    @property
    def five_hour_ring(self) -> LimitRow | None:
        """The outer ring: the busiest 5-hour window, of any model pool."""
        return self._busiest(LimitWindow.FIVE_HOUR)

    @property
    def long_ring(self) -> LimitRow | None:
        """The inner ring: the busiest weekly window of any pool, else the monthly one (Codex's free plan)."""
        return self._busiest(LimitWindow.WEEKLY) or self._busiest(LimitWindow.MONTHLY)

    @property
    def tooltip(self) -> str:
        """The tile's tooltip: name and plan, then what both rings show, the machine and why it cannot be reached,
        then the configuration and the launch method."""
        title = self.name + _SEPARATOR + self.plan if self.has_plan else self.name
        rings = _SEPARATOR.join(
            f"{ring.label} {ring.percent_text}"
            if ring.group is None
            else f"{ring.label} {ring.percent_text} ({ring.group})"
            for ring in (self.five_hour_ring, self.long_ring)
            if ring is not None
        )
        tip = title + "\n" + rings if rings else title
        tip = tip + "\n" + self.machine_tip if self.machine_tip else tip
        tip = tip + "\n" + self.unavailable_text if self.unavailable_text else tip
        tip = tip + "\n" + self.config_tip if self.config_tip else tip
        return tip + "\n" + self.launch_tip if self.launch_tip else tip

    @property
    def has_no_data(self) -> bool:
        return self.no_data_text is not None

    @property
    def has_updated(self) -> bool:
        return bool(self.updated_text)

    @property
    def has_plan(self) -> bool:
        return bool(self.plan)

    def new_agent_request(self, folder: str) -> LaunchRequest:
        """ "New agent" with this tile selected: its agent, on this subscription; its sign-in first if it needs one."""
        return LaunchRequest(
            folder=folder, account_id=self.id, agent=self.agent, sign_in=self.sign_in_first, machine_id=self.machine_id
        )

    def _busiest(self, window: LimitWindow) -> LimitRow | None:
        """The window's row with the highest percent; the first of equals, as LINQ's MaxBy."""
        best: LimitRow | None = None
        for limit in self.limits:
            if limit.window is window and (best is None or limit.percent > best.percent):
                best = limit
        return best


@dataclass(frozen=True, slots=True)
class RecentEntry:
    """A line of Recent: the session and whether it is pinned."""

    session: RecentSession
    is_pinned: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class RecentRow:
    """A finished session.

    account_id: the Codex subscription whose folder holds the thread; resuming runs there.
    last_activity: when the session was last active: a pin remembers it.
    is_pinned: pinned to the top of Recent (config pinned_sessions): a pin replaces the history glyph.
    machine_id: the machine the session ran on (resuming runs there); None = this computer.
    local_folder: a server's session: the local folder its copy is of (recent_places); None when none.
    """

    session_id: str
    title: str
    details: str
    cwd: str
    agent: AgentKind = AgentKind.CLAUDE
    account_id: str | None = None
    last_activity: datetime = field(default_factory=lambda: datetime.min.replace(tzinfo=UTC))
    tip: SessionTip = EMPTY_TIP
    is_pinned: bool = False
    machine_id: str | None = None
    local_folder: str | None = None

    @property
    def is_not_pinned(self) -> bool:
        return not self.is_pinned

    @property
    def is_local(self) -> bool:
        return is_local_machine(self.machine_id)

    @property
    def resume_folder(self) -> str | None:
        """Where Resume starts the agent: this computer's folder, or for a server's session the local folder its copy is
        of (the launch finds the copy through the mapping); None when no mapping is left."""
        return self.cwd if self.is_local else self.local_folder

    def to_session(self) -> RecentSession:
        """The session back from the row, for a pin."""
        return RecentSession(
            session_id=self.session_id,
            title=self.title,
            cwd=self.cwd,
            last_activity=self.last_activity,
            agent=self.agent,
            account_id=self.account_id,
            prompt_text="",
            machine_id=self.machine_id,
        )


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionRow:
    """A running session. waiting: the agent waits for a tool call to be approved.

    machine_id: the machine the session runs on; None = this computer. With pid it names the session.
    detached: a server's session in the tray's tmux that no terminal here shows now: a click attaches one again.
    headless: an agent another one runs without a terminal: a click does nothing, Stop ends the run.
    machine_name: the server's name, the row's machine mark; "" for this computer.
    attaching: a terminal is being attached to this detached session (asked, no terminal shows it yet).
    local_folder: the local folder mapped to a server's session's folder (Open folder opens it); None when none.
    has_conflicts: the session's folder has conflicts or a diverged branch: Resolve opens their place in the settings.
    """

    pid: int
    proc_start: int | None
    started_at: datetime
    session_id: str
    title: str
    details: str
    working: bool
    has_percent: bool
    percent: float
    percent_text: str
    warn: bool
    cwd: str
    agent: AgentKind = AgentKind.CLAUDE
    waiting: bool = False
    tip: SessionTip = EMPTY_TIP
    machine_id: str | None = None
    detached: bool = False
    headless: bool = False
    machine_name: str = ""
    attaching: bool = False
    local_folder: str | None = None
    has_conflicts: bool = False

    @property
    def is_local(self) -> bool:
        """A session of this computer: its window and its folder are here."""
        return is_local_machine(self.machine_id)

    @property
    def is_server(self) -> bool:
        """A server's session: the row carries its machine's mark."""
        return not self.is_local

    @property
    def show_focus(self) -> bool:
        """ "Go to window": this computer's session, or a server's that a terminal here shows."""
        return not self.headless and (self.is_local or not self.detached)

    @property
    def show_attach(self) -> bool:
        """ "Attach a terminal": a server's session no terminal here shows, while no attach is on its way."""
        return self.is_server and self.detached and not self.attaching

    @property
    def can_open_folder(self) -> bool:
        """Open folder: this computer's folder, or the local folder a server's session's copy is of."""
        return self.is_local or self.local_folder is not None

    @property
    def folder_to_open(self) -> str | None:
        return self.cwd if self.is_local else self.local_folder
