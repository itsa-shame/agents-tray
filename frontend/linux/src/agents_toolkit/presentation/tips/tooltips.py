"""Session rows' tooltips: a running session's and a finished one's (UI/Components/Tips/Helpers/SessionTooltips.cs).

C# reads CardRows.ContextWarnPercent; here the threshold lives in this module and card.card_rows takes it from here,
since card_rows builds its rows' tips with these functions. The state word of a running session ("working", "needs
approval"…) is shared with card_rows too. Prompts split on white space as session_search.terms does (String.Split).
"""

from __future__ import annotations

from datetime import datetime, tzinfo

from agents_toolkit.domain import accounts as account_rules
from agents_toolkit.domain import agents
from agents_toolkit.domain.text import cut, is_null_or_white_space, utf16_length
from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.history.session_search import terms
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.tips.models import SessionTip, TipFact
from agents_toolkit.protocol.models import AccountsState, ActiveSession, AgentKind, RecentSession, SessionStatus

MAX_PROMPT_LENGTH = 300
"""A prompt longer than this is cut before the view's own line limit."""

CONTEXT_WARN_PERCENT = 80
"""CardRows.ContextWarnPercent: a context this full shows in the warning colour."""

_SEPARATOR = " · "
_TIME_FORMAT = "%Y-%m-%d %H:%M"


def active(
    session: ActiveSession, texts: Texts, accounts: AccountsState, now: datetime, zone: tzinfo | None = None
) -> SessionTip:
    """A running session's tip; `zone` None shows the start in the local time zone."""
    who = _who(session.agent, session.machine_id, session.account_id, accounts, texts)
    who.append(state_word(session.status, session.agent, texts))
    return _tip(
        texts,
        session.title,
        who,
        session.context_percent,
        session.used_tokens,
        session.window_tokens,
        [],
        _facts(session.model, TipFact(texts.tooltip_started, _when(session.started_at, texts, now, zone)), texts),
        session.cwd,
    )


def recent(
    session: RecentSession,
    texts: Texts,
    now: datetime,
    accounts: AccountsState | None = None,
    zone: tzinfo | None = None,
) -> SessionTip:
    """A finished session's tip, with its prompts one per line."""
    prompts = [prompt for prompt in (_cut(line) for line in session.prompt_text.split("\n")) if prompt]
    return _tip(
        texts,
        session.title,
        _who(session.agent, session.machine_id, session.account_id, accounts, texts),
        session.context_percent,
        session.used_tokens,
        session.window_tokens,
        prompts,
        _facts(
            session.model, TipFact(texts.tooltip_last_active, _when(session.last_activity, texts, now, zone)), texts
        ),
        session.cwd,
    )


def state_word(status: SessionStatus, agent: AgentKind, texts: Texts) -> str:
    """What a running session does: working, waiting for the user, running (an agent that does not say), else idle."""
    match status:
        case SessionStatus.BUSY:
            return texts.working
        case SessionStatus.WAITING:
            return texts.waiting
        case SessionStatus.UNKNOWN if agent != AgentKind.CLAUDE:
            return texts.running
        case _:
            return texts.idle


def tokens_text(used: int | None, window: int | None, texts: Texts) -> str:
    """ "412k of 1M"; "" unless both numbers are known."""
    if used is None or window is None:
        return ""
    return texts.format_with(texts.tokens_of, formatting.tokens(used), formatting.tokens(window))


def _tip(
    texts: Texts,
    title: str,
    who: list[str],
    percent: int | None,
    used: int | None,
    window: int | None,
    prompts: list[str],
    facts: list[TipFact],
    folder: str,
) -> SessionTip:
    tokens = tokens_text(used, window, texts)
    context = (
        _SEPARATOR.join(part for part in (formatting.percent(percent), tokens) if part)
        if percent is not None
        else texts.no_context
    )
    return SessionTip(
        title,
        _SEPARATOR.join(who),
        texts.tooltip_context,
        percent is not None,
        float(min(max(percent if percent is not None else 0, 0), 100)),
        context,
        percent is not None and percent >= CONTEXT_WARN_PERCENT,
        texts.tooltip_prompts,
        tuple(prompts),
        tuple(facts),
        folder,
    )


def _who(
    agent: AgentKind, machine_id: str | None, account_id: str | None, accounts: AccountsState | None, texts: Texts
) -> list[str]:
    """The agent, and the subscription's name (of the session's machine) when the agent has subscriptions and the
    session's is known."""
    who = [agents.display_name(agent)]
    if agents.has_subscriptions(agent) and account_id is not None and accounts is not None:
        account = account_rules.find(accounts, account_id, machine_id)
        if account is not None and account.agent == agent:
            who.append(texts.account_name(account))
    return who


def _facts(model: str | None, time: TipFact, texts: Texts) -> list[TipFact]:
    if model is None or is_null_or_white_space(model):
        return [time]
    return [TipFact(texts.tooltip_model, model), time]


def _when(time: datetime, texts: Texts, now: datetime, zone: tzinfo | None) -> str:
    """ "2026-11-28 14:50 · 10m ago", in the local time zone (or the given one)."""
    local = time.astimezone(zone) if zone is not None else time.astimezone()
    ago = texts.format_with(texts.ago, formatting.duration(now - time, texts.language))
    return local.strftime(_TIME_FORMAT) + _SEPARATOR + ago


def _cut(prompt: str) -> str:
    """The prompt on one line, its white space collapsed, cut after MAX_PROMPT_LENGTH characters with an ellipsis."""
    line = " ".join(terms(prompt))
    return cut(line, MAX_PROMPT_LENGTH) + "…" if utf16_length(line) > MAX_PROMPT_LENGTH else line
