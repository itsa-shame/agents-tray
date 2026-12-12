"""Subscriptions named across machines (Domain/Accounts/SubscriptionKeys.cs, AccountsState.cs, Config/PinnedSessions.cs,
Launch/Methods/LaunchMethods.cs, Protocol/BackendStateViews.cs): two machines may each have a subscription `main`."""

from __future__ import annotations

import dataclasses
from datetime import UTC, datetime
from types import MappingProxyType

import pytest

from agents_tray.domain import accounts, config, launch, machine_views, pinned, subscription_keys
from agents_tray.domain import launch_methods as methods
from agents_tray.domain.sessions import recent_from, to_pinned_session
from agents_tray.protocol.models import (
    Account,
    AccountError,
    AccountsState,
    AgentKind,
    AgentLaunchConfigs,
    AgentVersionPref,
    LaunchConfig,
    PinnedSession,
    RecentSession,
    ServerSettings,
)

NOW = datetime(2026, 11, 17, 12, 3, 20, tzinfo=UTC)
SERVER = "build-server"


def server_account(account_id: str, agent: AgentKind = AgentKind.CLAUDE, *, main: bool = True) -> Account:
    return Account(id=account_id, name="Main", is_main=main, created_at=NOW, agent=agent, machine_id=SERVER)


def merged() -> AccountsState:
    """This computer's subscriptions, then the server's main Claude and Codex ones (C#'s WithServer)."""
    local = accounts.initial(NOW)
    return dataclasses.replace(
        local,
        accounts=(*local.accounts, server_account(accounts.MAIN_ID), server_account("codex", AgentKind.CODEX)),
    )


@pytest.mark.parametrize(
    ("machine_id", "account_id", "key"),
    [(None, "main", "main"), ("local", "work", "work"), (SERVER, "main", "build-server/main")],
)
def test_a_key_is_the_id_on_this_computer_and_machine_slash_id_on_a_server(
    machine_id: str | None, account_id: str, key: str
) -> None:
    assert subscription_keys.key_of(machine_id, account_id) == key
    parts = subscription_keys.split(key)
    assert parts is not None
    assert parts.account_id == account_id
    assert parts.machine_id == (None if machine_id in (None, "local") else machine_id)
    assert parts.text == key


@pytest.mark.parametrize("bad", ["", "Main", "local/main", "a/b/c", "/main", "srv/", "srv/Main", None])
def test_what_is_no_key_is_refused(bad: str | None) -> None:
    assert subscription_keys.split(bad) is None
    assert not subscription_keys.is_key(bad)


def test_a_key_is_on_its_machine_only() -> None:
    assert subscription_keys.is_on("main", None)
    assert subscription_keys.is_on("main", "local")
    assert not subscription_keys.is_on("main", SERVER)
    assert subscription_keys.is_on("build-server/main", SERVER)
    assert not subscription_keys.is_on("build-server/main", None)
    assert subscription_keys.same_machine(None, "local")
    assert not subscription_keys.same_machine(None, SERVER)


def test_two_machines_with_a_subscription_main_are_found_apart() -> None:
    state = merged()

    local_main = accounts.find(state, accounts.MAIN_ID)
    remote_main = accounts.find(state, accounts.MAIN_ID, SERVER)
    assert local_main is not None
    assert remote_main is not None
    assert local_main.is_local
    assert not remote_main.is_local
    assert remote_main.key == "build-server/main"
    assert accounts.find_key(state, "build-server/main") is remote_main
    assert accounts.main_of(state, AgentKind.CLAUDE) is local_main
    assert len(accounts.of(state, AgentKind.CLAUDE)) == 2
    assert len(accounts.local(state)) == 3


def test_a_default_may_be_a_server_s_while_it_is_listed_else_this_computer_s_main() -> None:
    state = merged()
    remote_main = accounts.find(state, accounts.MAIN_ID, SERVER)
    assert remote_main is not None

    changed = accounts.set_default_to(state, remote_main).value
    assert changed is not None
    assert changed.default_account_id == "build-server/main"
    assert accounts.default_for(changed, AgentKind.CLAUDE) is remote_main
    gone = dataclasses.replace(changed, accounts=accounts.local(changed))
    assert accounts.default_key_of(gone, AgentKind.CLAUDE) == "build-server/main"
    assert accounts.default_for(gone, AgentKind.CLAUDE).key == accounts.MAIN_ID


def test_a_change_touches_this_computer_s_subscriptions_only() -> None:
    work = Account(id="work", name="Work", is_main=False, protected_token="c", created_at=NOW, agent=AgentKind.CLAUDE)
    state = dataclasses.replace(merged(), accounts=(*merged().accounts, dataclasses.replace(work, machine_id=SERVER)))

    assert accounts.rename(state, "work", "Office").error is AccountError.NOT_FOUND
    assert accounts.remove(state, "work").error is AccountError.NOT_FOUND
    added = accounts.add_with_token(state, "Work", "sk-ant-" + "x" * 40, lambda token: token, NOW).value
    assert added is not None
    assert added.accounts[-1].id == "work"
    assert added.accounts[-1].is_local


def test_a_local_pin_and_a_server_pin_of_the_same_session_are_two_pins() -> None:
    local = PinnedSession(id="s-1", agent=AgentKind.CODEX, title="Fix", cwd="/home/user/site", last_activity=NOW)
    remote = dataclasses.replace(local, machine_id=SERVER, cwd="/home/agents-tray/projects/site")

    pins = pinned.pin(pinned.pin(pinned.NONE, local), remote)
    assert pins == (remote, local)
    assert pinned.contains(pins, "s-1")
    assert pinned.contains(pins, "s-1", SERVER)
    assert pinned.unpin(pins, "s-1", SERVER) == (local,)
    assert pinned.unpin(pins, "s-1") == (remote,)
    assert pinned.key_of(remote) == "build-server/s-1"


def test_a_pin_keeps_its_session_s_machine_and_gives_it_back() -> None:
    session = RecentSession(
        session_id="s-2", title="Port", cwd="/srv", last_activity=NOW, agent=AgentKind.CODEX, prompt_text="",
        machine_id=SERVER,
    )  # fmt: skip

    pin = to_pinned_session(session)
    assert pin.machine_id == SERVER
    assert recent_from(pin).machine_id == SERVER
    assert to_pinned_session(dataclasses.replace(session, machine_id="local")).machine_id is None


def test_a_launch_method_names_a_server_s_subscription_by_its_key() -> None:
    chosen = methods.with_subscription(methods.NONE, AgentKind.CLAUDE, "build-server/main", "kitty")
    chosen = methods.with_subscription(chosen, AgentKind.CLAUDE, accounts.MAIN_ID, "foot")

    assert methods.for_subscription(chosen, AgentKind.CLAUDE, "build-server/main") == "kitty"
    assert methods.for_subscription(chosen, AgentKind.CLAUDE, accounts.MAIN_ID) == "foot"
    assert [choice.account_id for choice in chosen.subscriptions] == ["build-server/main", "main"]
    assert methods.with_subscription(methods.NONE, AgentKind.CLAUDE, "local/main", "kitty") == methods.NONE


def test_a_server_s_subscription_uses_the_server_s_launch_configurations() -> None:
    fast = LaunchConfig(id="fast", name="Fast", arguments=(), environment=())
    server_configs = AgentLaunchConfigs(
        items=(fast,), default_id=None, subscriptions=MappingProxyType({"codex": "fast"}), machine_id=SERVER
    )
    servers = (
        ServerSettings(
            machine_id=SERVER,
            launch_configs={AgentKind.CODEX: server_configs},
            versions={AgentKind.CODEX: AgentVersionPref(pinned="0.172.0")},
        ),
    )
    settings = config.defaults("/home/user")

    remote = machine_views.launch_configs_of(settings, servers, SERVER, AgentKind.CODEX)
    assert launch.for_subscription(remote, "codex") == fast
    local = machine_views.launch_configs_of(settings, servers, None, AgentKind.CODEX)
    assert launch.for_subscription(local, "codex") != fast
    missing = machine_views.launch_configs_of(settings, (), SERVER, AgentKind.CODEX)
    assert missing.machine_id == SERVER
    assert missing.items == ()
    assert machine_views.versions_of(settings, servers, SERVER)[AgentKind.CODEX].pinned == "0.172.0"
    assert machine_views.versions_of(settings, servers, None) is settings.versions
