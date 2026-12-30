"""The folder mappings' rules: the mapping a server's session works in, its mark, what wants resolving, which own
patterns read."""

from __future__ import annotations

import dataclasses

import pytest

from agents_toolkit.domain import folders
from agents_toolkit.domain.folders import FolderMark
from agents_toolkit.protocol.models import (
    ActiveSession,
    AgentKind,
    FolderActivity,
    FolderConflict,
    FolderConflictKind,
    FolderEntryKind,
    FolderProblem,
    FolderProblemKind,
    FolderSide,
    FolderState,
    SessionStatus,
)
from presentation.card.fakes import NOW

SERVER = "build-server"
COPY = "/home/agents-toolkit/projects/site-0a1b2c3d"
CONFLICT = FolderConflict(
    path="src/app.ts",
    kind=FolderConflictKind.BOTH_CHANGED,
    local=FolderSide(kind=FolderEntryKind.FILE, digest="47be03a0"),
    server=FolderSide(kind=FolderEntryKind.FILE, digest="4109cd55"),
)
PROBLEM = FolderProblem(kind=FolderProblemKind.SCAN, detail="invalid symbolic link", path="link-abs")
DIVERGED = FolderProblem(kind=FolderProblemKind.DIVERGED, detail="", ref="refs/heads/main")


def mapping(activity: FolderActivity = FolderActivity.IN_STEP, **changes: object) -> FolderState:
    state = FolderState(
        machine_id=SERVER, local_folder="/home/user/Projects/site", server_folder=COPY, activity=activity
    )
    return dataclasses.replace(state, **changes)


def session(machine_id: str | None = SERVER, cwd: str = COPY) -> ActiveSession:
    return ActiveSession(
        pid=4242,
        session_id="abc",
        title="Fixing tests",
        status=SessionStatus.BUSY,
        cwd=cwd,
        account_id="main",
        started_at=NOW,
        agent=AgentKind.CLAUDE,
        machine_id=machine_id,
    )


def test_a_server_session_works_in_the_mapping_whose_copy_is_its_folder() -> None:
    site = mapping()
    other = mapping(server_folder="/home/agents-toolkit/projects/notes-12345678")
    elsewhere = mapping(machine_id="gpu-server")

    assert folders.mapping_of((other, site), session()) is site
    assert folders.mapping_of((elsewhere,), session()) is None
    assert folders.mapping_of((site,), session(cwd=COPY + "/src")) is None
    assert folders.mapping_of((site,), session(machine_id=None)) is None
    assert folders.mapping_of((dataclasses.replace(site, machine_id="local"),), session(machine_id="local")) is None


@pytest.mark.parametrize(
    ("state", "mark"),
    [
        (mapping(FolderActivity.PAUSED, problems=(PROBLEM,), conflicts=(CONFLICT,)), FolderMark.PAUSED),
        (mapping(FolderActivity.IN_STEP, problems=(PROBLEM,), conflicts=(CONFLICT,)), FolderMark.PROBLEM),
        (mapping(FolderActivity.STOPPED, problems=(PROBLEM,)), FolderMark.PROBLEM),
        (mapping(FolderActivity.SYNCING, conflicts=(CONFLICT,)), FolderMark.CONFLICTS),
        (mapping(FolderActivity.IN_STEP, problems=(DIVERGED,)), FolderMark.CONFLICTS),
        (mapping(FolderActivity.PREPARING), FolderMark.PREPARING),
        (mapping(FolderActivity.FIRST_PASS), FolderMark.FIRST_PASS),
        (mapping(FolderActivity.STOPPED), FolderMark.STOPPED),
        (mapping(FolderActivity.IN_STEP), None),
        (mapping(FolderActivity.SYNCING), None),
    ],
    ids=[
        "paused",
        "problem",
        "stopped-problem",
        "conflicts",
        "diverged",
        "preparing",
        "first-pass",
        "stopped",
        "in-step",
        "syncing",
    ],
)
def test_a_mapping_is_marked_by_pause_then_problems_then_conflicts_then_activity(
    state: FolderState, mark: FolderMark | None
) -> None:
    assert folders.mark_of(state) is mark


def test_conflicts_and_a_diverged_branch_want_resolving_and_other_problems_do_not() -> None:
    history = FolderProblem(kind=FolderProblemKind.HISTORY, detail="fetch failed")

    assert folders.needs_resolving(mapping(conflicts=(CONFLICT,)))
    assert folders.needs_resolving(mapping(problems=(DIVERGED,)))
    assert not folders.needs_resolving(mapping(problems=(history,)))
    assert not folders.needs_resolving(None)
    assert folders.to_resolve(mapping(conflicts=(CONFLICT,), problems=(DIVERGED, history))) == 2


@pytest.mark.parametrize(
    ("pattern", "valid"),
    [
        ("bin/", True),
        ("/web/**/dist", True),
        ("!/.env.example", True),
        ("a\\[b", True),
        ("", False),
        ("!", False),
        ("/", False),
        ("//", False),
        ("[unclosed", False),
        ("{a,b", False),
        ("two\nlines", False),
        ("   ", False),
    ],
)
def test_a_pattern_is_one_mutagen_reads(pattern: str, valid: bool) -> None:
    assert folders.is_valid_ignore(pattern) is valid
