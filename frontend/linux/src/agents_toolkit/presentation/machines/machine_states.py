"""What the screens say about a machine's link (docs/protocol/types.md, MachineConnection; the Windows client's
Components/Machines/Helpers/MachineStates.cs): the state in a word, the problem with what to do and when the backend
tries again, the address as ssh would name it. This computer is always there. The same rules in the three clients."""

from __future__ import annotations

from datetime import datetime, tzinfo

from agents_toolkit.domain.machines import DEFAULT_PORT
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import Machine, MachineConnectionState, ServerProblem, SshEndpoint

_NONE = "—"


def state_text(machine: Machine, texts: Texts) -> str:
    """The table's state column: a dash for this computer, else how the link stands."""
    if machine.is_local:
        return _NONE
    return texts.connection_state(machine.connection.state if machine.connection is not None else None)


def is_available(machine: Machine | None) -> bool:
    """A launch, a sign-in or a call can reach the machine now: this computer, or a connected server."""
    return machine is None or machine.is_local or (machine.connection is not None and machine.connection.is_connected)


def memory_text(machine: Machine, texts: Texts) -> str:
    """A server's part of the shared memory in a line (docs/shared-memory/PLAN.md, stage M3): connected with the
    store's build, linked while the store does not answer there, not connected, or nothing of it there; with why the
    last step failed when one did. A dash for this computer and before the server's first answer."""
    memory = machine.memory
    if machine.is_local or memory is None:
        return _NONE
    if memory.connected and memory.reachable:
        text = texts.format_with(texts.machine_memory_connected, memory.version or "?")
    elif memory.connected:
        text = texts.machine_memory_unreachable
    elif memory.version is not None:
        text = texts.machine_memory_off
    else:
        text = texts.machine_memory_none
    return f"{text}. {memory.error}" if memory.error else text


def needs_update(machine: Machine) -> bool:
    """The server part is of another build or protocol: Update is what helps."""
    return machine.connection is not None and machine.connection.state == MachineConnectionState.NEEDS_UPDATE


def problem_text(machine: Machine, texts: Texts, zone: tzinfo | None = None) -> str | None:
    """Why the server is not connected, with what to do and when the backend tries again ("… (tries again at
    12:03:50)"); None while it is connected or connecting, and for this computer. `zone`: the clock's time zone (None:
    this computer's)."""
    connection = machine.connection
    if machine.is_local or connection is None:
        return None
    if connection.state in (MachineConnectionState.CONNECTED, MachineConnectionState.CONNECTING):
        return None
    problem = connection.problem
    if problem is None:
        needs = connection.state == MachineConnectionState.NEEDS_UPDATE
        problem = ServerProblem.OTHER_BUILD if needs else ServerProblem.FAILED
    text = texts.server_problem_text(problem, connection.build)
    if connection.retry_at is None:
        return text
    return f"{text} ({texts.format_with(texts.retry_at, clock(connection.retry_at, zone))})"


def unavailable_text(machine: Machine, texts: Texts) -> str:
    """The short reason a server's tile is unavailable, for "New agent"'s tooltip: "build box is not connected:
    unreachable"."""
    state = machine.connection.state if machine.connection is not None else None
    return texts.format_with(texts.machine_not_connected, machine.name, texts.connection_state(state))


def address(endpoint: SshEndpoint | None) -> str:
    """The address as ssh names it: `user@host`, with `:port` when it is not 22; empty for none."""
    if endpoint is None:
        return ""
    host = f"[{endpoint.address}]" if ":" in endpoint.address else endpoint.address
    port = "" if endpoint.port == DEFAULT_PORT else f":{endpoint.port}"
    return f"{endpoint.user}@{host}{port}"


def clock(at: datetime, zone: tzinfo | None = None) -> str:
    """The time of day in the user's zone (None: this computer's), as a clock shows it."""
    return at.astimezone(zone).strftime("%H:%M:%S")
