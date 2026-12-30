"""What the screens say about a machine and a probe (the Windows client's MachineHelpersTests.cs): availability, the
state and the problem with its retry time, the address as ssh names it, the probe's findings, decision 20."""

from __future__ import annotations

import dataclasses
from datetime import UTC, timedelta

import pytest

from agents_toolkit.presentation.machines import existing_choices, machine_states, probe_findings
from agents_toolkit.presentation.machines.models import ExistingAction, ProbeFinding
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    LOCAL_MACHINE_ID,
    AgentKind,
    ExistingInstall,
    ExistingInstallKind,
    Language,
    Machine,
    MachineConnection,
    MachineConnectionState,
    MachineMemory,
    MachineProbe,
    RootAccess,
    ServerProblem,
    SshEndpoint,
)
from presentation.machines.fakes import NOW

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
ENDPOINT = SshEndpoint(address="203.0.113.10", port=22, user="agents-toolkit")


def server(connection: MachineConnection | None) -> Machine:
    return Machine(id="build-box", name="build box", endpoint=ENDPOINT, connection=connection)


def link(state: MachineConnectionState, **changes: object) -> MachineConnection:
    return dataclasses.replace(MachineConnection(state=state, since=NOW), **changes)


def probe(**changes: object) -> MachineProbe:
    return dataclasses.replace(MachineProbe(free_megabytes=0, systemd=True, missing_packages=()), **changes)


def found(kind: ExistingInstallKind, build: str | None = None) -> ExistingInstall:
    return ExistingInstall(kind=kind, build=build, user_created=True, packages_added=())


def test_this_computer_is_always_available_and_has_no_state_or_problem() -> None:
    local = Machine(id=LOCAL_MACHINE_ID, name="workstation")

    assert machine_states.is_available(local)
    assert machine_states.is_available(None)
    assert machine_states.state_text(local, EN) == "—"
    assert machine_states.problem_text(local, EN, UTC) is None


def test_a_server_s_memory_reads_as_its_link_stands() -> None:
    def server(memory: MachineMemory | None) -> Machine:
        endpoint = SshEndpoint(address="203.0.113.10", port=22, user="agents-toolkit")
        return Machine(id="build-server", name="build box", endpoint=endpoint, memory=memory)

    text = machine_states.memory_text
    assert text(Machine(id=LOCAL_MACHINE_ID, name="workstation"), EN) == "—"
    assert text(server(None), EN) == "—"
    assert text(server(MachineMemory()), EN) == "not set up"
    assert text(server(MachineMemory(version="3.7.5")), EN) == "not connected"
    assert (
        text(server(MachineMemory(version="3.7.5", connected=True)), EN)
        == "linked, but the store does not answer through the connection"
    )
    assert text(server(MachineMemory(version="3.7.5", connected=True, reachable=True)), EN) == "connected (store 3.7.5)"
    assert text(server(MachineMemory(error="the upload was cut short")), EN) == "not set up. the upload was cut short"


def test_a_server_is_available_only_while_connected() -> None:
    assert machine_states.is_available(server(link(MachineConnectionState.CONNECTED)))
    assert not machine_states.is_available(server(link(MachineConnectionState.CONNECTING)))
    assert not machine_states.is_available(server(None))
    assert machine_states.state_text(server(None), EN) == "not checked yet"
    assert machine_states.state_text(server(link(MachineConnectionState.CONNECTED)), RU) == "подключён"


def test_an_unreachable_server_says_why_what_to_do_and_when_it_is_tried_again() -> None:
    unreachable = server(
        link(
            MachineConnectionState.UNREACHABLE,
            problem=ServerProblem.UNREACHABLE,
            retry_at=NOW + timedelta(seconds=50),
        )
    )

    assert machine_states.problem_text(unreachable, EN, UTC) == (
        "The server does not answer. Check that it runs and that this computer reaches its address and port. "
        "(tries again at 12:00:50)"
    )
    assert machine_states.unavailable_text(unreachable, EN) == "build box is not connected: unreachable"
    assert machine_states.problem_text(server(link(MachineConnectionState.CONNECTING)), EN, UTC) is None


def test_a_server_of_another_build_names_it_and_asks_for_an_update() -> None:
    other = server(link(MachineConnectionState.NEEDS_UPDATE, build="0.9.0+old"))

    assert machine_states.needs_update(other)
    assert (
        machine_states.problem_text(other, EN, UTC)
        == "The server part there is of another build (0.9.0+old). Update it."
    )


@pytest.mark.parametrize(
    ("address", "port", "text"),
    [
        ("203.0.113.10", 22, "agents-toolkit@203.0.113.10"),
        ("server.example", 2222, "agents-toolkit@server.example:2222"),
        ("2001:db8::1", 22, "agents-toolkit@[2001:db8::1]"),
    ],
)
def test_the_address_reads_as_ssh_names_it(address: str, port: int, text: str) -> None:
    assert machine_states.address(dataclasses.replace(ENDPOINT, address=address, port=port)) == text
    assert machine_states.address(None) == ""


def test_a_probe_lists_the_system_root_space_and_what_setup_installs() -> None:
    probed = probe(
        os_name="Ubuntu 26.04 LTS",
        cpu="x86_64",
        root_access=RootAccess.SUDO_PASSWORD,
        free_megabytes=48_000,
        missing_packages=("tmux", "bubblewrap"),
    )

    findings = probe_findings.of(probed, (AgentKind.CLAUDE, AgentKind.CODEX), EN)

    assert findings == (
        ProbeFinding("System:", "Ubuntu 26.04 LTS (x86_64)"),
        ProbeFinding("Administrator rights:", "sudo with the password"),
        ProbeFinding("Free in /home:", "50.3 GB"),
        ProbeFinding(
            "Will install:",
            "packages: tmux, bubblewrap; the tray's server part (account agents-toolkit); Claude, Codex",
        ),
    )


def test_what_a_probe_could_not_tell_is_left_out() -> None:
    assert probe_findings.system_text(probe(os_id="debian", os_version="12")) == "debian 12"
    assert probe_findings.system_text(probe(cpu="aarch64")) == "aarch64"
    assert probe_findings.install_text(probe(), (), RU) == "серверная часть трея (учётная запись agents-toolkit)"
    assert len(probe_findings.of(probe(), (), EN)) == 1


@pytest.mark.parametrize(
    ("kind", "action"),
    [
        (ExistingInstallKind.OLDER, ExistingAction.UPDATE_IN_PLACE),
        (ExistingInstallKind.CURRENT, ExistingAction.SET_UP_AGAIN),
        (ExistingInstallKind.INCOMPLETE, ExistingAction.SET_UP_AGAIN),
        (ExistingInstallKind.NEWER, ExistingAction.CLEAN_ONLY),
        (ExistingInstallKind.FOREIGN, ExistingAction.CLEAN_ONLY),
        (ExistingInstallKind.BROKEN, ExistingAction.CLEAN_ONLY),
    ],
)
def test_decision_20_updates_this_install_s_part_and_cleans_the_rest(
    kind: ExistingInstallKind, action: ExistingAction
) -> None:
    assert existing_choices.set_up_action(kind) is action


def test_only_a_part_found_through_a_session_asks_for_a_choice() -> None:
    there = found(ExistingInstallKind.FOREIGN)

    assert existing_choices.asks_for_choice(probe(session="s", existing=there))
    assert not existing_choices.asks_for_choice(probe(existing=there))
    assert not existing_choices.asks_for_choice(probe(session="s"))


def test_a_newer_part_names_both_builds_and_an_older_one_its_own() -> None:
    assert EN.existing_text(found(ExistingInstallKind.NEWER, "0.11.0+new"), "0.10.0+abc") == (
        "It is of a newer build (0.11.0+new) than this tray (0.10.0+abc). Update this tray, or clean the server to "
        "set it up with this build."
    )
    assert "(0.9.0+old)" in RU.existing_text(found(ExistingInstallKind.OLDER, "0.9.0+old"), "0.10.0+abc")
