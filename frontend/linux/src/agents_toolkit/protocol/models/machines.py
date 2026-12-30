"""The machines and setting a server up (docs/protocol/types.md, README Machines)."""

from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime
from typing import override

from .._wire import BOOL, DATETIME, INT, STR, Field, enum_of, list_of, obj, opt, register
from .enums import (
    AgentKind,
    ExistingInstallKind,
    MachineConnectionState,
    RootAccess,
    ServerArchitecture,
    ServerProblem,
    SetupAuth,
    SetupFailureReason,
    SetupStep,
    StepState,
)
from .memory import MachineMemory

LOCAL_MACHINE_ID = "local"


"""This computer's machine id (MachineIds.Local): what an absent machineId means."""


def is_local_machine(machine_id: str | None) -> bool:
    """MachineIds.IsLocal: no machine id, or this computer's."""
    return machine_id is None or machine_id == LOCAL_MACHINE_ID


@dataclass(frozen=True, slots=True, kw_only=True)
class CleanData:
    """AgentsToolkit.Domain.Machines.CleanData: the data a clean removes besides the server part (the clean dialog's
    checkboxes); with all three the service user and its home go too."""

    sign_ins: bool
    transcripts: bool
    projects: bool

    @property
    def is_everything(self) -> bool:
        """Not on the wire: all three, so the service user is removed too."""
        return self.sign_ins and self.transcripts and self.projects


CLEAN_EVERYTHING = CleanData(sign_ins=True, transcripts=True, projects=True)


"""CleanData.Everything: the service user is removed too."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ExistingInstall:
    """AgentsToolkit.Domain.Machines.ExistingInstall: a server part the probe found on a server, by its install record."""

    kind: ExistingInstallKind
    build: str | None = None
    user_created: bool
    packages_added: tuple[str, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class HostKeyOffer:
    """AgentsToolkit.Domain.Machines.HostKeyOffer: a server's host key as it presents it now, for the user to confirm
    before the first login; no key type and fingerprint when no key came (the failure says why)."""

    address: str
    port: int
    trusted: bool
    key_type: str | None = None
    fingerprint: str | None = None
    failure: SetupFailure | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineConnection:
    """AgentsToolkit.Domain.Machines.MachineConnection: how the local backend's link to a server stands now (machines.list,
    machines.changed); never stored. While it is not connected the server's subscriptions and their last usage stay in
    the answers and its sessions do not."""

    state: MachineConnectionState
    since: datetime
    problem: ServerProblem | None = None
    detail: str | None = None
    build: str | None = None
    retry_at: datetime | None = None

    @property
    def is_connected(self) -> bool:
        """Not on the wire: the server's data is in the answers now."""
        return self.state == MachineConnectionState.CONNECTED


@dataclass(frozen=True, slots=True, kw_only=True)
class Machine:
    """AgentsToolkit.Domain.Config.Machines.Machine: this computer (id "local") or a server reached over SSH, with how the
    local backend's link to it stands (`connection`; None for this computer)."""

    id: str
    name: str
    endpoint: SshEndpoint | None = None
    known_build: str | None = None
    connection: MachineConnection | None = None
    memory: MachineMemory | None = None
    """The server's part of the shared memory as it last answered; None for this computer and before a server's first
    answer."""

    @property
    def is_local(self) -> bool:
        """Not on the wire: this computer is the machine whose id is "local"."""
        return self.id == LOCAL_MACHINE_ID


@dataclass(frozen=True, slots=True, kw_only=True)
class SshEndpoint:
    """AgentsToolkit.Domain.Config.Machines.SshEndpoint: how the tray reaches a server; never a key or a password."""

    address: str
    port: int
    user: str
    identity_file: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineProbe:
    """AgentsToolkit.Domain.Machines.MachineProbe: what the setup login found on a server, and the setup session it opened
    (no session when the login or root access failed; a failure and a session when only a clean is possible)."""

    session: str | None = None
    failure: SetupFailure | None = None
    os_id: str | None = None
    os_version: str | None = None
    os_name: str | None = None
    cpu: str | None = None
    architecture: ServerArchitecture | None = None
    root_access: RootAccess | None = None
    free_megabytes: int
    glibc: str | None = None
    systemd: bool
    missing_packages: tuple[str, ...]
    existing: ExistingInstall | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineProgress:
    """AgentsToolkit.Domain.Machines.MachineProgress: a step of a run as it goes (machines.progress); `run` is the id the
    client chose."""

    run: str
    step: SetupStep
    state: StepState
    agent: AgentKind | None = None
    output: str | None = None
    failure: SetupFailure | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineRunOutcome:
    """AgentsToolkit.Domain.Machines.MachineRunOutcome: how a setup, an update or a clean ended."""

    machine: Machine | None = None
    failure: SetupFailure | None = None
    kept_packages: tuple[str, ...]

    @property
    def succeeded(self) -> bool:
        """Not on the wire: the run ended well when it has no failure."""
        return self.failure is None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachinesChange:
    """AgentsToolkit.Domain.Machines.MachinesChange: the stored servers changed (machines.changed); the machines as
    machines.list gives them now."""

    machines: tuple[Machine, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class PublicKeyFile:
    """AgentsToolkit.Domain.Machines.PublicKeyFile: a public key of the user's (one of ~/.ssh/*.pub), which setup
    authorizes for the service user; `identity_file` is the private key beside it, None when the key is in an agent."""

    path: str
    type: str
    fingerprint: str
    comment: str | None = None
    identity_file: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SetupFailure:
    """AgentsToolkit.Domain.Machines.SetupFailure: why a host-key read, a probe or a run failed; `detail` is the raw text
    behind it (ssh's or the server's last lines, scrubbed of the password), never prose."""

    reason: SetupFailureReason
    detail: str
    step: SetupStep | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SetupLogin:
    """AgentsToolkit.Domain.Machines.SetupLogin: the setup login of the Add machine form, root or a sudo user; kept in
    memory for the setup session it opens, never stored. Its password is never printed (repr leaves it out)."""

    address: str
    port: int
    user: str
    auth: SetupAuth
    identity_file: str | None = None
    password: str | None = None

    @override
    def __repr__(self) -> str:
        """Everything but the password, for logs and test output."""
        password = "None" if self.password is None else "(hidden)"
        return (
            f"SetupLogin(address={self.address!r}, port={self.port!r}, user={self.user!r}, auth={self.auth!r}, "
            f"identity_file={self.identity_file!r}, password={password})"
        )


@dataclass(frozen=True, slots=True, kw_only=True)
class SetupRequest:
    """AgentsToolkit.Domain.Machines.SetupRequest: what the Add machine form asks of a setup, beyond the login its session
    holds; `public_key` is the .pub file to authorize for the service user."""

    name: str
    public_key: str
    agents: tuple[AgentKind, ...]
    agents_sudo: bool | None = None
    """True: the service user may use sudo without a password (decision 24); None leaves the rule as it is."""


register(
    CleanData,
    (
        Field("sign_ins", "signIns", BOOL),
        Field("transcripts", "transcripts", BOOL),
        Field("projects", "projects", BOOL),
    ),
)


register(
    ExistingInstall,
    (
        Field("kind", "kind", enum_of(ExistingInstallKind)),
        Field("build", "build", opt(STR)),
        Field("user_created", "userCreated", BOOL),
        Field("packages_added", "packagesAdded", list_of(STR)),
    ),
)


register(
    HostKeyOffer,
    (
        Field("address", "address", STR),
        Field("port", "port", INT),
        Field("trusted", "trusted", BOOL),
        Field("key_type", "keyType", opt(STR)),
        Field("fingerprint", "fingerprint", opt(STR)),
        Field("failure", "failure", opt(obj(SetupFailure))),
    ),
)


register(
    Machine,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("endpoint", "endpoint", opt(obj(SshEndpoint))),
        Field("known_build", "knownBuild", opt(STR)),
        Field("connection", "connection", opt(obj(MachineConnection))),
        Field("memory", "memory", opt(obj(MachineMemory))),
    ),
)


register(
    MachineConnection,
    (
        Field("state", "state", enum_of(MachineConnectionState)),
        Field("since", "since", DATETIME),
        Field("problem", "problem", opt(enum_of(ServerProblem))),
        Field("detail", "detail", opt(STR)),
        Field("build", "build", opt(STR)),
        Field("retry_at", "retryAt", opt(DATETIME)),
    ),
)


register(
    MachineProbe,
    (
        Field("session", "session", opt(STR)),
        Field("failure", "failure", opt(obj(SetupFailure))),
        Field("os_id", "osId", opt(STR)),
        Field("os_version", "osVersion", opt(STR)),
        Field("os_name", "osName", opt(STR)),
        Field("cpu", "cpu", opt(STR)),
        Field("architecture", "architecture", opt(enum_of(ServerArchitecture))),
        Field("root_access", "rootAccess", opt(enum_of(RootAccess))),
        Field("free_megabytes", "freeMegabytes", INT),
        Field("glibc", "glibc", opt(STR)),
        Field("systemd", "systemd", BOOL),
        Field("missing_packages", "missingPackages", list_of(STR)),
        Field("existing", "existing", opt(obj(ExistingInstall))),
    ),
)


register(
    MachineProgress,
    (
        Field("run", "run", STR),
        Field("step", "step", enum_of(SetupStep)),
        Field("state", "state", enum_of(StepState)),
        Field("agent", "agent", opt(enum_of(AgentKind))),
        Field("output", "output", opt(STR)),
        Field("failure", "failure", opt(obj(SetupFailure))),
    ),
)


register(
    MachineRunOutcome,
    (
        Field("machine", "machine", opt(obj(Machine))),
        Field("failure", "failure", opt(obj(SetupFailure))),
        Field("kept_packages", "keptPackages", list_of(STR)),
    ),
)


register(
    MachinesChange,
    (Field("machines", "machines", list_of(obj(Machine))),),
)


register(
    PublicKeyFile,
    (
        Field("path", "path", STR),
        Field("type", "type", STR),
        Field("fingerprint", "fingerprint", STR),
        Field("comment", "comment", opt(STR)),
        Field("identity_file", "identityFile", opt(STR)),
    ),
)


register(
    SetupFailure,
    (
        Field("reason", "reason", enum_of(SetupFailureReason)),
        Field("detail", "detail", STR),
        Field("step", "step", opt(enum_of(SetupStep))),
    ),
)


register(
    SetupLogin,
    (
        Field("address", "address", STR),
        Field("port", "port", INT),
        Field("user", "user", STR),
        Field("auth", "auth", enum_of(SetupAuth)),
        Field("identity_file", "identityFile", opt(STR)),
        Field("password", "password", opt(STR)),
    ),
)


register(
    SetupRequest,
    (
        Field("name", "name", STR),
        Field("public_key", "publicKey", STR),
        Field("agents", "agents", list_of(enum_of(AgentKind))),
        Field("agents_sudo", "agentsSudo", opt(BOOL)),
    ),
)


register(
    SshEndpoint,
    (
        Field("address", "address", STR),
        Field("port", "port", INT),
        Field("user", "user", STR),
        Field("identity_file", "identityFile", opt(STR)),
    ),
)
