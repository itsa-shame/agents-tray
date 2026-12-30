"""Turns sessions, subscriptions and usage into the texts and values the card shows
(UI/Components/Card/Helpers/CardRows.cs)."""

from __future__ import annotations

import dataclasses
from collections.abc import Iterable
from datetime import UTC, datetime

from agents_toolkit.domain import accounts as account_rules
from agents_toolkit.domain import agents, folders, sessions
from agents_toolkit.domain.folders import FolderMark
from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.card.models import AccountRow, LimitLevel, LimitRow, RecentRow, SessionRow
from agents_toolkit.presentation.card.recent_places import RecentPlaces
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.tips import tooltips
from agents_toolkit.protocol.models import (
    Account,
    AccountsState,
    AccountUsage,
    ActiveSession,
    AgentKind,
    FolderState,
    LimitWindow,
    RecentSession,
    SessionsSnapshot,
    SessionStatus,
    WindowState,
)

CONTEXT_WARN_PERCENT = tooltips.CONTEXT_WARN_PERCENT
LIMIT_CAUTION_PERCENT = 80
LIMIT_CRITICAL_PERCENT = 95

_SEPARATOR = " · "
_NO_PERCENT = "—"


def session(
    active: ActiveSession,
    texts: Texts,
    accounts: AccountsState,
    show_agent: bool = False,
    now: datetime | None = None,
    mappings: Iterable[FolderState] = (),
    machine_name: str = "",
) -> SessionRow:
    """A running session's row.

    show_agent: whether to name the agent (more than one is installed).
    now: the moment the tooltip's "started … ago" counts from; None = now.
    mappings: the folder mappings; a server's session in a mapping's copy says how its files stand.
    machine_name: a server's name: the row's first detail and its mark; "" for this computer.
    """
    mapping = folders.mapping_of(mappings, active)
    parts: list[str] = []
    if machine_name:
        parts.append(machine_name)
    # Right after the server: the row's details end in "…" on a narrow card, and this one asks for something (U19).
    parts.append(_files_mark(mapping, texts))
    if show_agent:
        parts.append(agents.display_name(active.agent))
    parts.append(tooltips.tokens_text(active.used_tokens, active.window_tokens, texts) or texts.no_context)
    parts.append(tooltips.state_word(active.status, active.agent, texts))
    parts.append(sessions.folder_name(active))
    if agents.has_subscriptions(active.agent) and len(account_rules.of(accounts, active.agent)) > 1:
        account = account_rules.find(accounts, active.account_id, active.machine_id)
        if account is not None and account.agent == active.agent:
            parts.append(texts.account_name(account))
    # Last: "detached" says what a click does (U19), also after a subscription's name.
    if sessions.is_detached(active):
        parts.append(texts.detached)
    if sessions.is_headless(active):
        parts.append(texts.headless)

    percent = active.context_percent
    return SessionRow(
        pid=active.pid,
        proc_start=active.proc_start,
        started_at=active.started_at,
        session_id=active.session_id,
        title=active.title,
        details=_SEPARATOR.join(part for part in parts if part),
        working=sessions.working(active),
        has_percent=percent is not None,
        percent=float(percent) if percent is not None else 0.0,
        percent_text=formatting.percent(percent) if percent is not None else _NO_PERCENT,
        warn=percent is not None and percent >= CONTEXT_WARN_PERCENT,
        cwd=active.cwd,
        agent=active.agent,
        waiting=active.status == SessionStatus.WAITING,
        tip=tooltips.active(active, texts, accounts, now if now is not None else datetime.now(UTC)),
        machine_id=active.machine_id,
        detached=sessions.is_detached(active),
        headless=sessions.is_headless(active),
        machine_name=machine_name,
        local_folder=mapping.local_folder if mapping is not None else None,
        has_conflicts=folders.needs_resolving(mapping),
    )


def signs_in_first(subscription: Account, snapshot: SessionsSnapshot) -> bool:
    """Whether "New agent" on the subscription runs its agent's sign-in first (CardRows.SignsInFirst): a server's main
    Codex or Antigravity subscription whose agent that server's part of the scan does not list as signed in. This
    computer's agents ask for their sign-in themselves when they start; on a server Codex's browser sign-in cannot
    reach it."""
    return (
        not subscription.is_local
        and subscription.is_main
        and subscription.agent in (AgentKind.CODEX, AgentKind.ANTIGRAVITY)
        and subscription.agent not in sessions.signed_in_on(snapshot, subscription.machine_id)
    )


def account(
    subscription: Account,
    plan_label: str | None,
    usage: AccountUsage | None,
    is_default: bool,
    texts: Texts,
    now: datetime,
    show_agent: bool = False,
    machine_name: str = "",
) -> AccountRow:
    """A subscription of any agent.

    plan_label: the plan: Claude's main one from its credentials, a Claude folder's from its sign-in ("Not signed in"
    before one), a Codex or Antigravity one as the agent reports it.
    show_agent: whether to put the agent before the plan (other agents are listed too).
    machine_name: a server's name, after the plan and in the tooltip; "" for this computer.
    """
    plan = plan_label if plan_label is not None else ""
    limits = _limits(usage, texts, now)
    agent = agents.display_name(subscription.agent) if show_agent else ""
    shown_plan = _SEPARATOR.join(part for part in (agent, plan, machine_name) if part)
    if limits:
        no_data = None
    elif subscription.agent == AgentKind.ANTIGRAVITY:
        no_data = texts.no_agy_data_yet
    else:
        no_data = texts.no_usage_yet
    return AccountRow(
        id=subscription.id,
        name=texts.account_name(subscription),
        plan=shown_plan,
        is_default=is_default,
        can_remove=not subscription.is_main,
        limits=limits,
        no_data_text=no_data,
        updated_text=_updated_text(usage, texts, now),
        agent=subscription.agent,
        plan_name=plan,
        machine_id=subscription.machine_id,
        machine_name=machine_name,
        machine_tip=texts.format_with(texts.machine_tip, machine_name) if machine_name else "",
        has_folder=subscription.has_folder,
        is_master=subscription.is_master,
        shared_memory=subscription.shared_memory,
        shared_toolkit=subscription.shared_toolkit,
    )


def recent(
    finished: RecentSession,
    texts: Texts,
    now: datetime,
    show_agent: bool = False,
    pinned: bool = False,
    accounts: AccountsState | None = None,
    places: RecentPlaces | None = None,
) -> RecentRow:
    """A finished session's row.

    show_agent: whether to name the agent (more than one is installed). pinned: pinned to the top of Recent.
    accounts: the subscriptions, so the tip can name a Codex or Antigravity session's.
    places: a server's session: its server's name first, the local folder its copy is of (U20).
    """
    machine_name = places.machine_name(finished.machine_id) if places is not None else ""
    mapping = places.mapping_of(finished) if places is not None else None
    parts: list[str] = []
    if machine_name:
        parts.append(machine_name)
    if show_agent:
        parts.append(agents.display_name(finished.agent))
    parts.append(
        sessions.folder_name_of(mapping.local_folder) if mapping is not None else sessions.folder_name(finished)
    )
    parts.append(texts.format_with(texts.ago, formatting.duration(now - finished.last_activity, texts.language)))
    return RecentRow(
        session_id=finished.session_id,
        title=finished.title,
        details=_SEPARATOR.join(parts),
        cwd=finished.cwd,
        agent=finished.agent,
        account_id=finished.account_id,
        last_activity=finished.last_activity,
        is_pinned=pinned,
        tip=tooltips.recent(finished, texts, now, accounts),
        machine_id=finished.machine_id,
        local_folder=mapping.local_folder if mapping is not None else None,
    )


def _files_mark(mapping: FolderState | None, texts: Texts) -> str:
    """How the files of the session's folder mapping stand; empty without a mapping, in step or syncing."""
    mark = folders.mark_of(mapping) if mapping is not None else None
    match mark:
        case FolderMark.PAUSED:
            return texts.files_paused
        case FolderMark.PROBLEM:
            return texts.files_problem
        case FolderMark.CONFLICTS:
            return texts.files_conflicts
        case FolderMark.PREPARING:
            return texts.files_preparing
        case FolderMark.FIRST_PASS:
            return texts.files_first_pass
        case FolderMark.STOPPED:
            return texts.files_stopped
        case None:
            return ""


def _limits(usage: AccountUsage | None, texts: Texts, now: datetime) -> tuple[LimitRow, ...]:
    if usage is None:
        return ()
    previous_group: str | None = None
    rows: list[LimitRow] = []
    for window in usage.windows:
        rows.append(
            dataclasses.replace(
                _limit(_label(window.window, texts), window.state, texts, now),
                group=window.group,
                window=window.window,
                show_group=window.group is not None and window.group != previous_group,
            )
        )
        previous_group = window.group
    return tuple(rows)


def _label(window: LimitWindow, texts: Texts) -> str:
    match window:
        case LimitWindow.FIVE_HOUR:
            return texts.five_hour_limit
        case LimitWindow.MONTHLY:
            return texts.monthly_limit
        case _:
            return texts.weekly_limit


def _updated_text(usage: AccountUsage | None, texts: Texts, now: datetime) -> str:
    if usage is None:
        return ""
    return texts.format_with(texts.updated_ago, formatting.duration(now - usage.observed_at, texts.language))


def _limit(label: str, window: WindowState, texts: Texts, now: datetime) -> LimitRow:
    left = formatting.duration(window.resets_at - now, texts.language) if window.resets_at is not None else None
    if window.is_reset:
        reset = texts.window_reset
    elif left is not None:
        reset = texts.format_with(texts.resets_in, left)
    else:
        reset = ""
    if window.percent >= LIMIT_CRITICAL_PERCENT:
        level = LimitLevel.CRITICAL
    elif window.percent >= LIMIT_CAUTION_PERCENT:
        level = LimitLevel.CAUTION
    else:
        level = LimitLevel.NORMAL
    return LimitRow(
        label=label,
        percent=_clamp(window.percent, 0.0, 100.0),
        percent_text=formatting.percent(window.percent),
        reset_text=reset,
        level=level,
        reset_short=texts.window_reset if window.is_reset else (left if left is not None else ""),
    )


def _clamp(value: float, low: float, high: float) -> float:
    """Math.Clamp: NaN stays NaN."""
    if value < low:
        return low
    return high if value > high else value
