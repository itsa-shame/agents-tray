"""The subscriptions and their limits (docs/protocol/types.md): Account, AccountsState, AccountUsage."""

from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime

from .._wire import BOOL, DATETIME, FLOAT, STR, Field, enum_of, list_of, obj, opt, register
from .enums import AccountError, AgentKind, LimitWindow
from .machines import is_local_machine

SUBSCRIPTION_KEY_SEPARATOR = "/"


def subscription_key(machine_id: str | None, account_id: str) -> str:
    """SubscriptionKeys.Of (protocol 4, docs/protocol/README.md, Machines): how a setting names a subscription across
    machines: its id on this computer, `<machineId>/<id>` on a server."""
    return account_id if is_local_machine(machine_id) else f"{machine_id}{SUBSCRIPTION_KEY_SEPARATOR}{account_id}"


@dataclass(frozen=True, slots=True, kw_only=True)
class Account:
    id: str
    name: str
    is_main: bool
    protected_token: str | None = None
    created_at: datetime
    agent: AgentKind
    machine_id: str | None = None

    @property
    def key(self) -> str:
        """Not on the wire: the subscription's key (its id on this computer)."""
        return subscription_key(self.machine_id, self.id)

    @property
    def is_local(self) -> bool:
        """Not on the wire: a subscription of this computer."""
        return is_local_machine(self.machine_id)


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountUsage:
    account_id: str
    windows: tuple[UsageWindow, ...]
    observed_at: datetime
    plan: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountsChange:
    value: AccountsState | None = None
    error: AccountError | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountsState:
    """The subscriptions of this computer, then every server's the local backend has, each with its machine; each
    agent's default is a subscription key (a server's subscription may be the local user's default)."""

    accounts: tuple[Account, ...]
    default_account_id: str
    default_codex_account_id: str
    default_antigravity_account_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class DefaultChoice:
    id: str
    agent: AgentKind


@dataclass(frozen=True, slots=True, kw_only=True)
class SeedItem:
    key: str
    relative_path: str
    is_folder: bool
    skip_child: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class UsageWindow:
    window: LimitWindow
    group: str | None = None
    state: WindowState


@dataclass(frozen=True, slots=True, kw_only=True)
class WindowState:
    percent: float
    resets_at: datetime | None = None
    is_reset: bool


register(
    Account,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("is_main", "isMain", BOOL),
        Field("protected_token", "protectedToken", opt(STR)),
        Field("created_at", "createdAt", DATETIME),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    AccountUsage,
    (
        Field("account_id", "accountId", STR),
        Field("windows", "windows", list_of(obj(UsageWindow))),
        Field("observed_at", "observedAt", DATETIME),
        Field("plan", "plan", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    AccountsChange,
    (
        Field("value", "value", opt(obj(AccountsState))),
        Field("error", "error", opt(enum_of(AccountError))),
    ),
)


register(
    AccountsState,
    (
        Field("accounts", "accounts", list_of(obj(Account))),
        Field("default_account_id", "defaultAccountId", STR),
        Field("default_codex_account_id", "defaultCodexAccountId", STR),
        Field("default_antigravity_account_id", "defaultAntigravityAccountId", STR),
    ),
)


register(
    DefaultChoice,
    (
        Field("id", "id", STR),
        Field("agent", "agent", enum_of(AgentKind)),
    ),
)


register(
    SeedItem,
    (
        Field("key", "key", STR),
        Field("relative_path", "relativePath", STR),
        Field("is_folder", "isFolder", BOOL),
        Field("skip_child", "skipChild", opt(STR)),
    ),
)


register(
    UsageWindow,
    (
        Field("window", "window", enum_of(LimitWindow)),
        Field("group", "group", opt(STR)),
        Field("state", "state", obj(WindowState)),
    ),
)


register(
    WindowState,
    (
        Field("percent", "percent", FLOAT),
        Field("resets_at", "resetsAt", opt(DATETIME)),
        Field("is_reset", "isReset", BOOL),
    ),
)
