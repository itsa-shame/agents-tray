"""Protocol 4's types and calls (docs/protocol/README.md, Machines and A server's data): the samples the C# backend
writes read into typed values (Common/AgentsToolkit.Protocol.Tests/Json/ProtocolJsonTests.cs, the protocol 4 cases)."""

from __future__ import annotations

import asyncio
import json
from pathlib import Path
from typing import Any

from agents_toolkit.domain import accounts, pinned, sessions
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import from_json, list_of, obj, to_json
from agents_toolkit.protocol.models import (
    AccountsState,
    AgentKind,
    LaunchCommand,
    LaunchOutcomeCliMissing,
    Machine,
    MachineConnectionState,
    PublishedState,
    ServerProblem,
    SessionsSnapshot,
)
from presentation.shell.fakes import make_shell, settle

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
SERVER = "build-server"


def test_the_version_is_5() -> None:
    assert api.VERSION == 5


def test_a_server_s_connection_reads_typed_and_this_computer_has_none() -> None:
    local, server = from_json(list_of(obj(Machine)), FIXTURES["machines"]["value"])

    assert local.connection is None
    assert server.connection is not None
    assert server.connection.state is MachineConnectionState.UNREACHABLE
    assert server.connection.problem is ServerProblem.UNREACHABLE
    assert server.connection.retry_at is not None
    assert not server.connection.is_connected


def test_a_server_s_subscription_is_named_by_its_key_in_the_defaults_and_the_usage() -> None:
    state = from_json(obj(AccountsState), FIXTURES["accounts"]["value"])
    snapshot = from_json(obj(SessionsSnapshot), FIXTURES["sessions"]["value"])

    server_codex = accounts.default_for(state, AgentKind.CODEX)
    assert server_codex.machine_id == SERVER
    assert server_codex.key == "build-server/codex"
    usage = sessions.usage_for(snapshot, server_codex)
    assert usage is not None
    assert usage.plan == "Plus"
    assert sessions.usage_for(snapshot, accounts.find(state, accounts.MAIN_ID) or server_codex) is not None
    assert sessions.main_plan_of(snapshot, SERVER) == "Pro"
    assert sessions.main_plan_of(snapshot, None) == "Max 5x"
    assert sessions.installed_on(snapshot, SERVER) == (AgentKind.CLAUDE, AgentKind.CODEX)
    assert sessions.signed_in_on(snapshot, SERVER) == (AgentKind.CODEX,)
    assert sessions.installed_on(snapshot, "elsewhere") == ()
    part = sessions.server_of(snapshot, SERVER)
    assert part is not None
    assert part.stale


def test_the_published_state_carries_the_servers_own_settings_and_a_server_s_pin() -> None:
    published = from_json(obj(PublishedState), FIXTURES["published"]["value"])

    server = published.servers[0]
    assert server.machine_id == SERVER
    assert server.launch_configs[AgentKind.CODEX].machine_id == SERVER
    assert server.launch_configs[AgentKind.CODEX].subscriptions == {"codex": "fast"}
    assert server.versions[AgentKind.CODEX].pinned == "0.172.0"
    pins = published.config.pinned_sessions
    assert pinned.contains(pins, "11111111-2222-4333-8444-555555555569", SERVER)
    assert not pinned.contains(pins, "11111111-2222-4333-8444-555555555569")
    assert published.config.tiles["build-server/main"].color.value == "blue"


def test_a_launch_command_is_a_command_or_a_refusal() -> None:
    command, refusal = from_json(list_of(obj(LaunchCommand)), FIXTURES["commands"]["value"])

    assert command.spec is not None
    assert command.spec.arguments[-1] == "--device-auth"
    assert command.spec.working_directory == "/home/agents-toolkit"
    cli = "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli"
    assert refusal.refusal == LaunchOutcomeCliMissing(path=cli)
    assert to_json(obj(LaunchCommand), refusal) == {"refusal": {"kind": "cliMissing", "path": cli}}


def test_a_feed_names_its_machine_only_for_a_server() -> None:
    async def scenario() -> None:
        shell = make_shell()
        installations = shell.backend.installations
        await installations.cached_feed(AgentKind.CODEX)
        await installations.feed(AgentKind.CODEX, True, SERVER)
        await settle()

        assert shell.backend.params_of(api.INSTALLATIONS_CACHED_FEED) == [{"agent": "codex"}]
        assert shell.backend.params_of(api.INSTALLATIONS_FEED) == [
            {"machineId": SERVER, "agent": "codex", "refresh": True}
        ]

    asyncio.run(scenario())
