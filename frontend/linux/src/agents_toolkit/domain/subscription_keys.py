"""How a setting names a subscription across machines (Domain/Accounts/SubscriptionKeys.cs, SubscriptionKey.cs).

Protocol 4 (docs/protocol/README.md, Machines): a subscription's id is unique only within its machine (a server's main
Claude subscription is `main` too), so tile looks, launch-method choices, default subscriptions and a scan's usage are
keyed by its key: the id on this computer, `<machineId>/<id>` on a server. Neither kind of id can hold the slash.
"""

from __future__ import annotations

import re
from dataclasses import dataclass

from agents_toolkit.domain import ids
from agents_toolkit.protocol.models import SUBSCRIPTION_KEY_SEPARATOR, is_local_machine, subscription_key

SEPARATOR = SUBSCRIPTION_KEY_SEPARATOR

_SERVER_ID = re.compile(r"\A[a-z0-9][a-z0-9-]{0,39}\Z")


@dataclass(frozen=True, slots=True)
class SubscriptionKey:
    """A subscription named across machines: its machine (None = this computer) and its id there."""

    machine_id: str | None
    account_id: str

    @property
    def text(self) -> str:
        return subscription_key(self.machine_id, self.account_id)


def key_of(machine_id: str | None, account_id: str) -> str:
    """SubscriptionKeys.Of: the key of the subscription `account_id` on `machine_id` (None = this computer)."""
    return subscription_key(machine_id, account_id)


def is_server_id(machine_id: str | None) -> bool:
    """MachineIds.IsServerId: lower-case letters, digits and dashes, at most 40, never "local"."""
    return machine_id is not None and not is_local_machine(machine_id) and _SERVER_ID.match(machine_id) is not None


def split(key: str | None) -> SubscriptionKey | None:
    """The machine (None = this computer) and the subscription a key names; None when it is not a key."""
    if key is None:
        return None
    machine, separator, account = key.partition(SEPARATOR)
    if not separator:
        return SubscriptionKey(None, key) if ids.is_account_id(key) else None
    return SubscriptionKey(machine, account) if is_server_id(machine) and ids.is_account_id(account) else None


def is_key(key: str | None) -> bool:
    return split(key) is not None


def is_on(key: str, machine_id: str | None) -> bool:
    """Whether the key names a subscription of `machine_id` (None = this computer)."""
    parts = split(key)
    if parts is None:
        return False
    return parts.machine_id is None if is_local_machine(machine_id) else parts.machine_id == machine_id


def same_machine(first: str | None, second: str | None) -> bool:
    """Two machine ids name the same machine (None and "local" are both this computer)."""
    return is_local_machine(second) if is_local_machine(first) else first == second
