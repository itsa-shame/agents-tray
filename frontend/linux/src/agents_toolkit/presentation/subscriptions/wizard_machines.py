"""What the Add subscription window reads from MachineFacts about a machine (None: this computer; the Windows client's
Components/Subscriptions/Helpers/WizardMachines.cs): whether the agent is installed and signed in there, and whether the
machine can be asked now. A server counts as known once it is connected and its part of the scan has come."""

from __future__ import annotations

from agents_toolkit.domain import sessions
from agents_toolkit.presentation.machines import machine_states
from agents_toolkit.presentation.subscriptions.models import MachineFacts
from agents_toolkit.protocol.models import AgentKind, Machine, is_local_machine


def server(facts: MachineFacts, machine_id: str | None) -> Machine | None:
    """A stored server by its id; None for this computer and for one no longer stored."""
    if is_local_machine(machine_id):
        return None
    return next((machine for machine in facts.machines if machine.id == machine_id), None)


def is_ready(facts: MachineFacts, machine_id: str | None) -> bool:
    """This computer always; a server while it is connected and the scan holds its part."""
    if is_local_machine(machine_id):
        return True
    found = server(facts, machine_id)
    if found is None or not machine_states.is_available(found) or facts.scan is None:
        return False
    return sessions.server_of(facts.scan, machine_id) is not None


def is_installed(facts: MachineFacts, machine_id: str | None, agent: AgentKind) -> bool | None:
    """Whether the agent is installed there; None while that is not known (no scan, a server not read yet)."""
    if facts.scan is None:
        return None
    if is_local_machine(machine_id):
        return agent in facts.scan.installed
    return agent in sessions.installed_on(facts.scan, machine_id) if is_ready(facts, machine_id) else None


def is_signed_in(facts: MachineFacts, machine_id: str | None, agent: AgentKind) -> bool:
    """The agent's own login there, as the scan read it: Claude always; the main Codex or Antigravity subscription (its
    tile shows before the sign-in, so the tile does not count)."""
    if agent == AgentKind.CLAUDE:
        return True
    return facts.scan is not None and agent in sessions.signed_in_on(facts.scan, machine_id)


def local_name(facts: MachineFacts) -> str:
    """This computer's host name, from the machines; empty while they are not read yet."""
    return next((machine.name for machine in facts.machines if machine.is_local), "")
