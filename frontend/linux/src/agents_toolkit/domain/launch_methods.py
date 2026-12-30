"""Where agents start: the launch methods' codes, the default and each subscription's own method, and the apps the
backend found (Domain/Launch/Methods/LaunchAppIds.cs, LaunchMethods.cs, LaunchAppsSnapshot.cs, LaunchAppKind.cs).

A subscription's own method wins over the default; no default is the system's terminal (`LaunchAppsSnapshot.system_id`).
A choice names its subscription by key (domain.subscription_keys: a server's subscription's terminal is the local
user's choice too). The choices are kept in C#'s store order (agent, then subscription key), so two equal sets compare
equal as values.
"""

from __future__ import annotations

import dataclasses
import re

from agents_toolkit.domain import subscription_keys
from agents_toolkit.protocol.models import (
    AgentKind,
    LaunchApp,
    LaunchAppKind,
    LaunchAppsSnapshot,
    LaunchMethodChoice,
    LaunchMethods,
)

MAX_ID_LENGTH = 40
MAX_CHOICES = 120
"""LaunchMethods.MaxChoices: more subscription choices than this are ignored."""

WINDOWS_TERMINAL = "windows-terminal"
CONSOLE = "console"
MAC_TERMINAL = "mac-terminal"
LINUX_TERMINAL = "linux-terminal"
"""Linux: the terminal of Launch › Terminal (typed there, else picked automatically)."""
VS_CODE = "vscode"

NONE = LaunchMethods(default_id=None, subscriptions=())

_ID = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
_AGENT_ORDER: tuple[AgentKind, ...] = (AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY)


def is_id(app_id: str | None) -> bool:
    """LaunchAppIds.IsId: lower-case words joined by dashes, 40 characters at most."""
    return app_id is not None and 0 < len(app_id) <= MAX_ID_LENGTH and _ID.match(app_id) is not None


def is_ide(app: LaunchApp) -> bool:
    return app.kind != LaunchAppKind.TERMINAL


def choice_of(methods: LaunchMethods, agent: AgentKind, account_id: str) -> str | None:
    """The subscription's own method, or None when it follows the default."""
    return next(
        (
            choice.app_id
            for choice in methods.subscriptions
            if choice.agent == agent and choice.account_id == account_id
        ),
        None,
    )


def for_subscription(methods: LaunchMethods, agent: AgentKind, account_id: str) -> str | None:
    """The method a launch on the subscription uses: its own, else the default; None = the system's terminal."""
    own = choice_of(methods, agent, account_id)
    return own if own is not None else methods.default_id


def with_default(methods: LaunchMethods, app_id: str | None) -> LaunchMethods:
    """The default set; None (or a code that is not one) = the system's terminal."""
    return dataclasses.replace(methods, default_id=app_id if is_id(app_id) else None)


def with_subscription(methods: LaunchMethods, agent: AgentKind, account_id: str, app_id: str | None) -> LaunchMethods:
    """The subscription's own method set, or cleared with None (or a code that is not one) so it follows the default."""
    kept = [
        choice for choice in methods.subscriptions if not (choice.agent == agent and choice.account_id == account_id)
    ]
    if app_id is not None and is_id(app_id) and subscription_keys.is_key(account_id):
        kept.append(LaunchMethodChoice(agent=agent, account_id=account_id, app_id=app_id))
    return dataclasses.replace(methods, subscriptions=_ordered(kept))


def of(default_id: str | None, choices: tuple[LaunchMethodChoice, ...]) -> LaunchMethods:
    """LaunchMethods.Of: the choices read back, in their order: a bad one dropped, past MAX_CHOICES ignored."""
    methods = with_default(NONE, default_id)
    for choice in choices[:MAX_CHOICES]:
        methods = with_subscription(methods, choice.agent, choice.account_id, choice.app_id)
    return methods


def equals(first: LaunchMethods, second: LaunchMethods) -> bool:
    """By value, whatever order the choices came in."""
    return first.default_id == second.default_id and _ordered(first.subscriptions) == _ordered(second.subscriptions)


def app_ids(methods: LaunchMethods) -> tuple[str, ...]:
    """Every code the methods name: the default first, then the subscriptions', each once."""
    seen: list[str] = []
    for app_id in (methods.default_id, *(choice.app_id for choice in methods.subscriptions)):
        if app_id is not None and app_id not in seen:
            seen.append(app_id)
    return tuple(seen)


# LaunchAppsSnapshot


def find(apps: LaunchAppsSnapshot, app_id: str | None) -> LaunchApp | None:
    return None if app_id is None else next((app for app in apps.apps if app.id == app_id), None)


def resolve(apps: LaunchAppsSnapshot, choice: str | None) -> str:
    """The method a launch uses with `choice` (a subscription's or the default): it, else the system's terminal."""
    return choice if choice is not None else apps.system_id


def _ordered(choices: list[LaunchMethodChoice] | tuple[LaunchMethodChoice, ...]) -> tuple[LaunchMethodChoice, ...]:
    return tuple(sorted(choices, key=lambda choice: (_AGENT_ORDER.index(choice.agent), choice.account_id)))
