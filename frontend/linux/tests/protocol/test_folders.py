"""The folder mappings of IFoldersApi (R6): their samples, enums, calls and notification, and the launch outcome of a
folder without a mapping."""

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
    FOLDER_MAP_OUTCOME_CODEC,
    LAUNCH_OUTCOME_CODEC,
    CrlfFacts,
    FolderActivity,
    FolderAnswers,
    FolderConflictKind,
    FolderEntryKind,
    FolderKeep,
    FolderMapOutcomeMapped,
    FolderMapOutcomeRefused,
    FolderMapOutcomeReview,
    FolderPreparation,
    FolderProblemKind,
    FolderRefusal,
    FolderResolution,
    FolderReview,
    FoldersChange,
    FolderSource,
    FolderState,
    LaunchOutcomeAccessNotGiven,
    LaunchOutcomeFolderNotMapped,
    LineEndingChoice,
    MutagenInfo,
    OfferedServer,
    ServerAccessAnswer,
)
from support.fake_backend import FakeBackend, Handler, hello_answer, welcome

FIXTURES: dict[str, dict[str, Any]] = json.loads(
    (Path(__file__).parent.parent / "fixtures" / "protocol.json").read_text(encoding="utf-8")
)
SAMPLE_CODECS: dict[str, _wire.Codec[Any]] = {
    "folders": list_of(obj(FolderState)),
    "folders_change": obj(FoldersChange),
    "mutagen": obj(MutagenInfo),
    "folder_review": obj(FolderReview),
    "folder_map_outcomes": list_of(FOLDER_MAP_OUTCOME_CODEC),
    "folder_answers": obj(FolderAnswers),
    "folder_resolutions": list_of(obj(FolderResolution)),
    "outcomes": list_of(LAUNCH_OUTCOME_CODEC),
}
ENUM_NAMES: dict[type[enum.StrEnum], tuple[str, ...]] = {
    # In the C# declaration order: the first is default(T), what a missing value reads as.
    FolderActivity: ("preparing", "firstPass", "inStep", "syncing", "paused", "stopped"),
    FolderConflictKind: ("bothChanged", "bothCreated", "kindsDiffer", "other"),
    FolderEntryKind: ("missing", "file", "directory", "symlink", "other"),
    FolderKeep: ("local", "server"),
    FolderPreparation: ("download", "connecting", "history"),
    FolderSource: ("local", "server", "both"),
    FolderProblemKind: (
        "download",
        "unsupported",
        "daemon",
        "session",
        "connection",
        "scan",
        "transition",
        "halted",
        "gitMissing",
        "history",
        "diverged",
        "historyWaits",
    ),
    FolderRefusal: ("folderMissing", "lineEndingsNeeded", "uncommittedChanges", "invalidIgnore", "gitFailed"),
    LineEndingChoice: ("none", "lf", "crlf"),
}
SERVER = "build-server"
SITE = "/home/user/Projects/site"


def _sample[T](codec: _wire.Codec[T], name: str) -> T:
    return from_json(codec, FIXTURES[name]["value"])


def _text(value: object) -> str:
    return json.dumps(value, indent=2, ensure_ascii=False)


@pytest.mark.parametrize("name", sorted(SAMPLE_CODECS))
def test_a_folder_sample_comes_back_byte_for_byte(name: str) -> None:
    codec = SAMPLE_CODECS[name]

    assert _text(to_json(codec, _sample(codec, name))) == _text(FIXTURES[name]["value"])


@pytest.mark.parametrize("kind", list(ENUM_NAMES), ids=[kind.__name__ for kind in ENUM_NAMES])
def test_a_folder_enum_is_written_as_the_backend_names_it_in_its_order(kind: type[enum.StrEnum]) -> None:
    codec = enum_of(kind)

    assert tuple(to_json(codec, member) for member in kind) == ENUM_NAMES[kind]
    assert [from_json(codec, name) for name in ENUM_NAMES[kind]] == list(kind)


def test_the_states_read_into_typed_values_and_leave_out_what_they_lack() -> None:
    in_step, first_pass, paused, preparing = _sample(list_of(obj(FolderState)), "folders")

    assert (in_step.synced_from, in_step.history_moved_from) == (FolderSource.SERVER, FolderSource.LOCAL)
    assert in_step.synced_at is not None and first_pass.synced_at is None

    assert (in_step.activity, in_step.line_endings, in_step.repository) == (
        FolderActivity.IN_STEP,
        LineEndingChoice.CRLF,
        True,
    )
    assert [conflict.kind for conflict in in_step.conflicts] == [
        FolderConflictKind.BOTH_CHANGED,
        FolderConflictKind.KINDS_DIFFER,
    ]
    assert in_step.conflicts[1].local.digest is None
    assert in_step.conflicts[1].server.executable
    diverged = in_step.problems[0]
    assert (diverged.kind, diverged.ref, diverged.path) == (FolderProblemKind.DIVERGED, "refs/heads/main", None)
    assert first_pass.progress is not None
    assert (first_pass.progress.files, first_pass.progress.total_files) == (6000, 30002)
    assert (paused.activity, paused.problems[0].kind) == (FolderActivity.PAUSED, FolderProblemKind.CONNECTION)
    assert (preparing.preparing, preparing.exchanged_at) == (FolderPreparation.DOWNLOAD, None)
    written = cast(dict[str, object], to_json(obj(FolderState), preparing))
    assert "exchangedAt" not in written
    assert (written["conflicts"], written["lineEndings"]) == ([], "none")


def test_each_case_of_a_map_outcome_reads_by_its_kind() -> None:
    review, mapped, refused = _sample(list_of(FOLDER_MAP_OUTCOME_CODEC), "folder_map_outcomes")

    assert isinstance(review, FolderMapOutcomeReview)
    assert review.folder.crlf == CrlfFacts(files=4550, uncommitted=False)
    assert isinstance(mapped, FolderMapOutcomeMapped)
    assert mapped.folder.activity is FolderActivity.FIRST_PASS
    assert refused == FolderMapOutcomeRefused(reason=FolderRefusal.UNCOMMITTED_CHANGES, detail=" M README.md")


def test_a_launch_in_a_folder_without_a_mapping_carries_its_review() -> None:
    outcome = _sample(list_of(LAUNCH_OUTCOME_CODEC), "outcomes")[-2]

    assert outcome == LaunchOutcomeFolderNotMapped(review=_sample(obj(FolderReview), "folder_review"))
    assert cast(dict[str, object], to_json(LAUNCH_OUTCOME_CODEC, outcome))["kind"] == "folderNotMapped"


def test_a_launch_nobody_was_asked_about_carries_what_the_server_could_have() -> None:
    outcome = _sample(list_of(LAUNCH_OUTCOME_CODEC), "outcomes")[-1]

    assert isinstance(outcome, LaunchOutcomeAccessNotGiven)
    assert outcome.offer.servers == (
        OfferedServer(name="docs", has_secrets=False),
        OfferedServer(name="tracker", has_secrets=True),
    )
    assert outcome.offer.last == ServerAccessAnswer(servers=("docs",), guides=True, memory=False, agent_sessions=True)
    assert cast(dict[str, object], to_json(LAUNCH_OUTCOME_CODEC, outcome))["kind"] == "accessNotGiven"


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


def _returns(value: object) -> Handler:
    return lambda _: value


def _answers() -> dict[str, Any]:
    """The backend's result of each call, from the samples."""
    states = FIXTURES["folders"]["value"]
    return {
        "folders.list": states,
        "folders.map": FIXTURES["folder_map_outcomes"]["value"][1],
        "folders.unmap": None,
        "folders.setIgnores": states[0],
        "folders.resolve": states[0],
        "folders.exchange": states[1],
    }


def test_each_folders_call_sends_its_method_and_named_params() -> None:
    async def run() -> None:
        handlers = {method: _returns(answer) for method, answer in _answers().items()}
        backend = FakeBackend({api.HELLO: hello_answer(welcome()), **handlers})
        remote = await _connect(backend)
        folders = remote.folders
        answers = _sample(obj(FolderAnswers), "folder_answers")
        kept_local, kept_server = _sample(list_of(obj(FolderResolution)), "folder_resolutions")

        listed = await folders.list()
        mapped = await folders.map(SERVER, SITE)
        await folders.map(SERVER, SITE, answers)
        unmapped = await folders.unmap(SERVER, SITE, True)
        ignored = await folders.set_ignores(SERVER, SITE, ("!/.env.example",))
        await folders.resolve(SERVER, SITE, kept_local)
        resolved = await folders.resolve(SERVER, SITE, kept_server)
        exchanged = await folders.exchange(SERVER, SITE)

        sent = [(message["method"], message.get("params")) for message in backend.received[1:]]
        where = {"machineId": SERVER, "folder": SITE}
        assert sent == [
            ("folders.list", None),
            ("folders.map", where),
            ("folders.map", {**where, "answers": {"ignores": ["!/.env.example"], "lineEndings": "crlf"}}),
            ("folders.unmap", {**where, "deleteCopy": True}),
            ("folders.setIgnores", {**where, "ignores": ["!/.env.example"]}),
            ("folders.resolve", {**where, "resolution": {"keep": "local", "path": "src/app.ts"}}),
            ("folders.resolve", {**where, "resolution": {"keep": "server", "ref": "refs/heads/main"}}),
            ("folders.exchange", where),
        ]
        assert listed == _sample(list_of(obj(FolderState)), "folders")
        assert isinstance(mapped, FolderMapOutcomeMapped)
        assert unmapped is None
        assert ignored == resolved == listed[0]
        assert exchanged.activity is FolderActivity.FIRST_PASS
        await remote.close()

    asyncio.run(run())


def test_a_change_of_the_mappings_reaches_its_event() -> None:
    async def run() -> None:
        backend = FakeBackend({api.HELLO: hello_answer(welcome())})
        remote = await _connect(backend)
        changes: list[FoldersChange] = []
        remote.folders_changed.connect(changes.append)

        backend.send({"method": "folders.changed", "params": FIXTURES["folders_change"]["value"]})
        backend.send({"method": "folders.changed", "params": {"folders": [{"activity": "teleporting"}]}})
        await asyncio.sleep(0.05)

        assert changes == [_sample(obj(FoldersChange), "folders_change")]  # the unknown activity: logged
        await remote.close()

    asyncio.run(run())


def test_mutagen_s_facts_name_the_mapping_of_each_session_or_none() -> None:
    info = _sample(obj(MutagenInfo), "mutagen")

    assert (info.version, info.installed, info.daemon_running, info.error) == ("0.18.1", True, True, None)
    in_step, receiving, stray = info.sessions
    assert (in_step.status, in_step.machine_id, in_step.conflicts) == ("watching", "build-server", 2)
    assert (receiving.status, receiving.server_files, receiving.local_files) == ("staging-beta", 6000, 30002)
    assert (stray.machine_id, stray.local_folder, stray.paused, stray.last_error) == (None, None, True, "root deleted")
    assert api.FOLDERS_MUTAGEN == "folders.mutagen"
