"""Subscriptions and the default one of each agent (Domain/Accounts/Account.cs, AccountsState.cs, AccountsChange.cs).

Every change returns a new state, or why it was refused (`AccountsChange`). Ids are unique across agents; names are
unique within an agent, compared without case.
"""

from __future__ import annotations

import dataclasses
from collections.abc import Callable
from datetime import datetime

from agents_tray.domain import agents
from agents_tray.domain.ids import account_id_for
from agents_tray.domain.text import equals_ignore_case, trim, utf16_length
from agents_tray.protocol.models import Account, AccountError, AccountsChange, AccountsState, AgentKind

DEFAULT_MAIN_NAME = "Main"
MAX_NAME_LENGTH = 32
"""The longest name a subscription may have (the card's tiles and menus show it whole)."""

MAIN_ID = "main"
CODEX_MAIN_ID = "codex"
"""Codex's main account: the id its single login row always had (agents.login_id)."""
ANTIGRAVITY_MAIN_ID = "antigravity"

RESERVED_IDS: frozenset[str] = frozenset(
    {MAIN_ID, CODEX_MAIN_ID, agents.login_id(AgentKind.ANTIGRAVITY), agents.code(AgentKind.CLAUDE)}
)
"""Ids a new subscription never gets: the main accounts' and the agents' login rows, and "claude" for symmetry."""

_MIN_TOKEN_LENGTH = 30
_MAX_TOKEN_LENGTH = 512
_TOKEN_PREFIX = "sk-ant-"
_DEL = 0x7F

# Account (static members)


def main_account(created_at: datetime) -> Account:
    """Account.Main: Claude's main subscription, Claude Code's own login."""
    return _main(MAIN_ID, AgentKind.CLAUDE, created_at)


def codex_main_account(created_at: datetime) -> Account:
    """Account.CodexMain."""
    return _main(CODEX_MAIN_ID, AgentKind.CODEX, created_at)


def antigravity_main_account(created_at: datetime) -> Account:
    """Account.AntigravityMain."""
    return _main(ANTIGRAVITY_MAIN_ID, AgentKind.ANTIGRAVITY, created_at)


def main_account_of(agent: AgentKind, created_at: datetime) -> Account:
    """Account.MainOf: the main account of an agent."""
    match agent:
        case AgentKind.CODEX:
            return codex_main_account(created_at)
        case AgentKind.ANTIGRAVITY:
            return antigravity_main_account(created_at)
        case _:
            return main_account(created_at)


def is_valid_token(token: str) -> bool:
    """Whether a token looks like one from `claude setup-token`: its prefix, a sane length, printable ASCII."""
    return (
        token.startswith(_TOKEN_PREFIX)
        and _MIN_TOKEN_LENGTH <= utf16_length(token) <= _MAX_TOKEN_LENGTH
        and all(" " < char < chr(_DEL) for char in token)
    )


def _main(account_id: str, agent: AgentKind, created_at: datetime) -> Account:
    return Account(
        id=account_id, name=DEFAULT_MAIN_NAME, is_main=True, protected_token=None, created_at=created_at, agent=agent
    )


# AccountsChange


def is_ok(change: AccountsChange) -> bool:
    return change.error is None


def ok(value: AccountsState) -> AccountsChange:
    return AccountsChange(value=value, error=None)


def fail(error: AccountError) -> AccountsChange:
    return AccountsChange(value=None, error=error)


# AccountsState


def initial(now: datetime) -> AccountsState:
    """Each agent's main account, each the default of its agent."""
    return AccountsState(
        accounts=(main_account(now), codex_main_account(now), antigravity_main_account(now)),
        default_account_id=MAIN_ID,
        default_codex_account_id=CODEX_MAIN_ID,
        default_antigravity_account_id=ANTIGRAVITY_MAIN_ID,
    )


def main_id_of(agent: AgentKind) -> str:
    """The id of an agent's main account."""
    match agent:
        case AgentKind.CODEX:
            return CODEX_MAIN_ID
        case AgentKind.ANTIGRAVITY:
            return ANTIGRAVITY_MAIN_ID
        case _:
            return MAIN_ID


def default_for(state: AccountsState, agent: AgentKind) -> Account:
    """The default subscription of an agent; its main one when the stored default is gone or another agent's."""
    match agent:
        case AgentKind.CODEX:
            account_id = state.default_codex_account_id
        case AgentKind.ANTIGRAVITY:
            account_id = state.default_antigravity_account_id
        case _:
            account_id = state.default_account_id
    account = find(state, account_id)
    return account if account is not None and account.agent == agent else main_of(state, agent)


def default(state: AccountsState) -> Account:
    """AccountsState.Default: the default Claude subscription."""
    return default_for(state, AgentKind.CLAUDE)


def main_of(state: AccountsState, agent: AgentKind) -> Account:
    """The agent's main account; raises ValueError when the state has none (C#: InvalidOperationException)."""
    for account in state.accounts:
        if account.is_main and account.agent == agent:
            return account
    raise ValueError(f"{agents.display_name(agent)} has no subscriptions.")


def of(state: AccountsState, agent: AgentKind) -> tuple[Account, ...]:
    """The agent's subscriptions, in their order."""
    return tuple(account for account in state.accounts if account.agent == agent)


def find(state: AccountsState, account_id: str) -> Account | None:
    return next((account for account in state.accounts if account.id == account_id), None)


def add_with_token(
    state: AccountsState, name: str, token: str, protect: Callable[[str], str], now: datetime
) -> AccountsChange:
    """A Claude subscription from a `claude setup-token` token, stored as `protect` returns it (ITokenProtector)."""
    clean_name = trim(name)
    name_error = validate_name(state, AgentKind.CLAUDE, clean_name, None)
    if name_error is not None:
        return fail(name_error)
    clean_token = trim(token)
    if not is_valid_token(clean_token):
        return fail(AccountError.TOKEN_INVALID)
    account = Account(
        id=_new_id(state, clean_name),
        name=clean_name,
        is_main=False,
        protected_token=protect(clean_token),
        created_at=now,
        agent=AgentKind.CLAUDE,
    )
    return ok(dataclasses.replace(state, accounts=(*state.accounts, account)))


def add_with_folder(state: AccountsState, agent: AgentKind, name: str, now: datetime) -> AccountsChange:
    """A subscription of an agent whose other subscriptions live in folders of their own (agents.has_folders): a name
    only. It is the new state's last account. Raises ValueError for an agent without folders."""
    if not agents.has_folders(agent):
        raise ValueError(f"{agents.display_name(agent)} subscriptions are not folders.")
    clean_name = trim(name)
    name_error = validate_name(state, agent, clean_name, None)
    if name_error is not None:
        return fail(name_error)
    account = Account(
        id=_new_id(state, clean_name), name=clean_name, is_main=False, protected_token=None, created_at=now, agent=agent
    )
    return ok(dataclasses.replace(state, accounts=(*state.accounts, account)))


def rename(state: AccountsState, account_id: str, new_name: str) -> AccountsChange:
    account = find(state, account_id)
    if account is None:
        return fail(AccountError.NOT_FOUND)
    clean_name = trim(new_name)
    error = validate_name(state, account.agent, clean_name, account_id)
    if error is not None:
        return fail(error)
    accounts = tuple(
        dataclasses.replace(item, name=clean_name) if item.id == account_id else item for item in state.accounts
    )
    return ok(dataclasses.replace(state, accounts=accounts))


def remove(state: AccountsState, account_id: str) -> AccountsChange:
    """A main subscription stays; a removed default gives way to its agent's main one."""
    account = find(state, account_id)
    if account is None:
        return fail(AccountError.NOT_FOUND)
    if account.is_main:
        return fail(AccountError.MAIN_IMMUTABLE)
    return ok(
        AccountsState(
            accounts=tuple(item for item in state.accounts if item.id != account_id),
            default_account_id=MAIN_ID if state.default_account_id == account_id else state.default_account_id,
            default_codex_account_id=CODEX_MAIN_ID
            if state.default_codex_account_id == account_id
            else state.default_codex_account_id,
            default_antigravity_account_id=ANTIGRAVITY_MAIN_ID
            if state.default_antigravity_account_id == account_id
            else state.default_antigravity_account_id,
        )
    )


def set_default(state: AccountsState, account_id: str) -> AccountsChange:
    """Makes the account the default of its agent."""
    account = find(state, account_id)
    if account is None:
        return fail(AccountError.NOT_FOUND)
    match account.agent:
        case AgentKind.CODEX:
            return ok(dataclasses.replace(state, default_codex_account_id=account_id))
        case AgentKind.ANTIGRAVITY:
            return ok(dataclasses.replace(state, default_antigravity_account_id=account_id))
        case _:
            return ok(dataclasses.replace(state, default_account_id=account_id))


def validate_name(state: AccountsState, agent: AgentKind, name: str, except_id: str | None) -> AccountError | None:
    """Why `name` (already trimmed) cannot name a subscription of `agent`; None when it can. Names are unique within an
    agent: "Work" may be a Claude and a Codex subscription at once."""
    if name == "":
        return AccountError.NAME_REQUIRED
    if utf16_length(name) > MAX_NAME_LENGTH:
        return AccountError.NAME_TOO_LONG
    taken = any(
        account.agent == agent and account.id != except_id and equals_ignore_case(account.name, name)
        for account in state.accounts
    )
    return AccountError.NAME_TAKEN if taken else None


def _new_id(state: AccountsState, name: str) -> str:
    return account_id_for(name, [*(account.id for account in state.accounts), *RESERVED_IDS])
