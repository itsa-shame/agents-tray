"""The server setup of IMachinesApi (R3): its samples, enums, calls and notifications."""

from __future__ import annotations

import asyncio
import enum
import json
from pathlib import Path
from typing import Any, cast

import pytest

from agents_toolkit.protocol import _wire, api
from agents_toolkit.protocol._wire import enum_of, from_json, list_of, obj, to_json
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.connector import BackendClientOptions, BackendConnector, Channel
from agents_toolkit.protocol.models import (
    CLEAN_EVERYTHING,
    AgentKind,
    CleanData,
    ExistingInstall,
    ExistingInstallKind,
    HostKeyOffer,
    MachineProbe,
    MachineProgress,
    MachineRunOutcome,
    MachinesChange,
    PublicKeyFile,
    RootAccess,
    ServerArchitecture,
    SetupAuth,
    SetupFailure,
    SetupFailureReason,
    SetupLogin,
    SetupRequest,
    SetupStep,
    StepState,
)
from support.fake_backend import FakeBackend, Handler, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
SAMPLE_CODECS: dict[str, _wire.Codec[Any]] = {
    "host_keys": list_of(obj(HostKeyOffer)),
    "public_keys": list_of(obj(PublicKeyFile)),
    "setup_logins": list_of(obj(SetupLogin)),
    "probes": list_of(obj(MachineProbe)),
    "setup_request": obj(SetupRequest),
    "clean_data": obj(CleanData),
    "run_outcomes": list_of(obj(MachineRunOutcome)),
    "progress": list_of(obj(MachineProgress)),
    "machines_change": obj(MachinesChange),
}
ENUM_NAMES: dict[type[enum.StrEnum], tuple[str, ...]] = {
    # In the C# declaration order: the first is default(T), what a missing value reads as.
    SetupAuth: ("password", "keyFile", "sshConfig"),
    RootAccess: ("root", "sudoNoPassword", "sudoPassword"),
    ServerArchitecture: ("x64", "arm64"),
    ExistingInstallKind: ("current", "older", "newer", "incomplete", "foreign", "broken"),
    SetupStep: (
        "probe",
        "prepare",
        "packages",
        "serviceUser",
        "linger",
        "helper",
        "upload",
        "agent",
        "record",
        "verify",
        "clean",
        "confirm",
    ),
    StepState: ("running", "done", "skipped", "unavailable", "failed"),
    SetupFailureReason: (
        "sshMissing",
        "hostKeyUnknown",
        "hostKeyChanged",
        "authenticationFailed",
        "passwordExpired",
        "unreachable",
        "sudoMissing",
        "sudoPasswordNeeded",
        "wrongPassword",
        "notAllowed",
        "requireTty",
        "unsupportedOs",
        "unsupportedArchitecture",
        "oldGlibc",
        "lowSpace",
        "serviceUserTaken",
        "foreignInstall",
        "newerInstall",
        "brokenInstall",
        "notInstalled",
        "archiveMissing",
        "archiveDamaged",
        "stepFailed",
        "buildMismatch",
        "verifyFailed",
        "helperRefused",
        "sessionExpired",
        "busy",
        "cancelled",
        "failed",
    ),
}
PASSWORD = "correct horse battery staple"
FINGERPRINT = "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc"
SESSION = "0123456789abcdef0123456789abcdef"
SERVER = "build-server"


def _sample[T](codec: _wire.Codec[T], name: str) -> T:
    return from_json(codec, FIXTURES[name]["value"])


def _text(value: object) -> str:
    return json.dumps(value, indent=2, ensure_ascii=False)


@pytest.mark.parametrize("name", sorted(SAMPLE_CODECS))
def test_a_server_setup_sample_comes_back_byte_for_byte(name: str) -> None:
    codec = SAMPLE_CODECS[name]

    assert _text(to_json(codec, _sample(codec, name))) == _text(FIXTURES[name]["value"])


@pytest.mark.parametrize("kind", list(ENUM_NAMES), ids=[kind.__name__ for kind in ENUM_NAMES])
def test_an_enum_is_written_as_the_backend_names_it_in_its_order(kind: type[enum.StrEnum]) -> None:
    codec = enum_of(kind)

    assert tuple(to_json(codec, member) for member in kind) == ENUM_NAMES[kind]
    assert [from_json(codec, name) for name in ENUM_NAMES[kind]] == list(kind)


def test_a_missing_enum_reads_as_the_backend_s_first_member() -> None:
    failure = from_json(obj(SetupFailure), {"detail": "x"})

    assert failure.reason is SetupFailureReason.SSH_MISSING
    assert failure.step is None


def test_a_host_key_offer_has_the_key_or_says_why_none_came() -> None:
    offered, unreachable = _sample(list_of(obj(HostKeyOffer)), "host_keys")

    assert (offered.key_type, offered.fingerprint, offered.trusted, offered.failure) == (
        "ssh-ed25519",
        FINGERPRINT,
        False,
        None,
    )
    assert unreachable.key_type is None
    assert unreachable.failure == SetupFailure(
        reason=SetupFailureReason.UNREACHABLE,
        detail="ssh: connect to host 203.0.113.11 port 2222: Connection refused",
    )


def test_a_probe_reads_into_typed_values_and_writes_false_and_empty_values() -> None:
    ready, refused = _sample(list_of(obj(MachineProbe)), "probes")

    assert ready.session == SESSION
    assert (ready.architecture, ready.root_access, ready.free_megabytes) == (
        ServerArchitecture.X64,
        RootAccess.SUDO_PASSWORD,
        20480,
    )
    assert ready.existing == ExistingInstall(
        kind=ExistingInstallKind.OLDER,
        build="0.9.0+0123456789abcdef",
        user_created=True,
        packages_added=("tmux", "git", "libevent-core-2.1-7"),
    )
    assert refused.session is None
    assert refused.failure == SetupFailure(
        reason=SetupFailureReason.NOT_ALLOWED, detail="admin is not in the sudoers file.", step=SetupStep.PROBE
    )
    assert (refused.architecture, refused.root_access, refused.existing) == (ServerArchitecture.ARM64, None, None)
    written = cast(dict[str, object], to_json(obj(MachineProbe), refused))
    assert (written["systemd"], written["missingPackages"]) == (False, [])
    assert "session" not in written


def test_a_run_succeeded_unless_it_failed_and_that_is_not_on_the_wire() -> None:
    set_up, cleaned, failed = _sample(list_of(obj(MachineRunOutcome)), "run_outcomes")

    assert [outcome.succeeded for outcome in (set_up, cleaned, failed)] == [True, True, False]
    assert set_up.machine is not None
    assert set_up.machine.id == SERVER
    assert cleaned.kept_packages == ("libssl3",)
    assert failed.failure is not None
    assert failed.failure.step is SetupStep.PACKAGES
    assert "succeeded" not in cast(dict[str, object], to_json(obj(MachineRunOutcome), failed))
    assert from_json(obj(MachineRunOutcome), {}) == MachineRunOutcome(kept_packages=())


def test_everything_is_all_three_kinds_of_data_and_is_not_on_the_wire() -> None:
    data = _sample(obj(CleanData), "clean_data")

    assert not data.is_everything
    assert CLEAN_EVERYTHING.is_everything
    assert to_json(obj(CleanData), CLEAN_EVERYTHING) == {"signIns": True, "transcripts": True, "projects": True}


def test_a_setup_login_never_shows_its_password() -> None:
    logins = _sample(list_of(obj(SetupLogin)), "setup_logins")
    with_password, key_file, ssh_config = logins

    assert with_password.password == PASSWORD  # the backend needs it: it is on the wire
    assert key_file.password == PASSWORD
    for text in (repr(logins), str(with_password), f"{key_file}"):
        assert PASSWORD not in text
    assert repr(with_password) == (
        "SetupLogin(address='203.0.113.10', port=22, user='admin', auth=<SetupAuth.PASSWORD: 'password'>, "
        "identity_file=None, password=(hidden))"
    )
    assert repr(ssh_config).endswith("identity_file=None, password=None)")


def _options() -> BackendClientOptions:
    return BackendClientOptions(
        instance_dir=Path("/home/user/.local/share/AgentsToolkit/backend"),
        client_name="agents-toolkit",
        executable=None,
        arguments=(),
        start_timeout=2.0,
        build="b1",
    )


async def _connect(backend: FakeBackend) -> RemoteBackend:
    async def open_channel(_: Path) -> Channel | None:
        return backend.channel

    return await RemoteBackend.connect(_options(), BackendConnector(_options(), open_channel, lambda _e, _a: None))


def _answers() -> dict[str, Any]:
    """The backend's result of each call, from the samples."""
    offer = FIXTURES["host_keys"]["value"][0]
    keys = FIXTURES["public_keys"]["value"]
    outcomes = FIXTURES["run_outcomes"]["value"]
    return {
        "machines.hostKey": offer,
        "machines.trustHostKey": {**offer, "trusted": True},
        "machines.publicKeys": keys,
        "machines.createKey": keys[1],
        "machines.probe": FIXTURES["probes"]["value"][0],
        "machines.setUp": outcomes[0],
        "machines.update": outcomes[0],
        "machines.clean": outcomes[1],
        "machines.remove": None,
        "machines.rename": FIXTURES["machines"]["value"][1],
        "machines.cancel": True,
        "machines.endSession": None,
    }


def _returns(value: object) -> Handler:
    return lambda _: value


def test_each_server_setup_call_sends_its_method_and_named_params() -> None:
    async def run() -> None:
        answers = _answers()
        handlers = {method: _returns(answer) for method, answer in answers.items()}
        backend = FakeBackend({api.HELLO: hello_answer(welcome()), **handlers})
        remote = await _connect(backend)
        machines = remote.machines
        login = from_json(obj(SetupLogin), FIXTURES["setup_logins"]["value"][0])
        request = _sample(obj(SetupRequest), "setup_request")
        data = _sample(obj(CleanData), "clean_data")

        offer = await machines.host_key("203.0.113.10", 22)
        trusted = await machines.trust_host_key("203.0.113.10", 22, FINGERPRINT)
        keys = await machines.public_keys()
        created = await machines.create_key()
        probe = await machines.probe(login)
        set_up = await machines.set_up("add-1", SESSION, request)
        updated = await machines.update("update-1", SERVER)
        cleaned = await machines.clean("clean-1", SERVER, None, data)
        await machines.clean("clean-2", None, SESSION, CLEAN_EVERYTHING)
        removed = await machines.remove(SERVER)
        renamed = await machines.rename(SERVER, "build box")
        cancelled = await machines.cancel("add-1")
        ended = await machines.end_session(SESSION)

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        everything = {"signIns": True, "transcripts": True, "projects": True}
        assert sent == [
            ("machines.hostKey", {"address": "203.0.113.10", "port": 22}),
            ("machines.trustHostKey", {"address": "203.0.113.10", "port": 22, "fingerprint": FINGERPRINT}),
            ("machines.publicKeys", None),
            ("machines.createKey", None),
            ("machines.probe", {"login": FIXTURES["setup_logins"]["value"][0]}),
            ("machines.setUp", {"run": "add-1", "session": SESSION, "request": FIXTURES["setup_request"]["value"]}),
            ("machines.update", {"run": "update-1", "machineId": SERVER}),
            ("machines.clean", {"run": "clean-1", "machineId": SERVER, "data": FIXTURES["clean_data"]["value"]}),
            ("machines.clean", {"run": "clean-2", "session": SESSION, "data": everything}),
            ("machines.remove", {"machineId": SERVER}),
            ("machines.rename", {"machineId": SERVER, "name": "build box"}),
            ("machines.cancel", {"run": "add-1"}),
            ("machines.endSession", {"session": SESSION}),
        ]
        assert (offer.fingerprint, offer.trusted, trusted.trusted) == (FINGERPRINT, False, True)
        assert [key.identity_file for key in keys] == ["/home/user/.ssh/id_ed25519", None]
        assert created.path == "/home/user/.ssh/agent.pub"
        assert probe.root_access is RootAccess.SUDO_PASSWORD
        assert set_up == updated == from_json(obj(MachineRunOutcome), answers["machines.setUp"])
        assert cleaned.kept_packages == ("libssl3",)
        assert (removed, cancelled, ended) == (None, True, None)
        assert renamed.id == FIXTURES["machines"]["value"][1]["id"]
        await remote.close()

    asyncio.run(run())


def test_progress_and_a_change_of_the_machines_reach_their_events() -> None:
    async def run() -> None:
        backend = FakeBackend({api.HELLO: hello_answer(welcome())})
        remote = await _connect(backend)
        progress: list[MachineProgress] = []
        changes: list[MachinesChange] = []
        remote.machines_progress.connect(progress.append)
        remote.machines_changed.connect(changes.append)

        for step in FIXTURES["progress"]["value"]:
            backend.send({"method": "machines.progress", "params": step})
        backend.send({"method": "machines.progress", "params": {"run": "add-1", "step": "teleport", "state": "done"}})
        backend.send({"method": "machines.changed", "params": FIXTURES["machines_change"]["value"]})
        await asyncio.sleep(0.05)

        assert progress == list(_sample(list_of(obj(MachineProgress)), "progress"))  # the unknown step: logged
        assert [(step.step, step.state) for step in progress] == [
            (SetupStep.PACKAGES, StepState.RUNNING),
            (SetupStep.AGENT, StepState.DONE),
            (SetupStep.LINGER, StepState.UNAVAILABLE),
            (SetupStep.VERIFY, StepState.FAILED),
        ]
        assert progress[0].output == "Setting up tmux (3.3a-3) ..."
        assert progress[1].agent is AgentKind.CODEX
        assert progress[3].failure is not None
        assert progress[3].failure.reason is SetupFailureReason.BUILD_MISMATCH
        assert changes == [_sample(obj(MachinesChange), "machines_change")]
        assert [machine.is_local for machine in changes[0].machines] == [True, False]
        await remote.close()

    asyncio.run(run())
