"""A folder mapping in words, the review before its first copy and a mapping's details (the Windows client's
FolderViewModelsTests.cs)."""

from __future__ import annotations

import asyncio
import dataclasses

from agents_toolkit.presentation.folders import folder_states, ignore_lines
from agents_toolkit.presentation.folders.details_view_model import FolderDetailsViewModel
from agents_toolkit.presentation.folders.models import FolderStatus
from agents_toolkit.presentation.folders.review_view_model import FolderReviewViewModel
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    CrlfFacts,
    FolderActivity,
    FolderAnswers,
    FolderConflict,
    FolderConflictKind,
    FolderEntryKind,
    FolderKeep,
    FolderPreparation,
    FolderProblem,
    FolderProblemKind,
    FolderProgress,
    FolderResolution,
    FolderReview,
    FolderSide,
    FolderState,
    Language,
    LineEndingChoice,
)
from presentation.machines.fakes import NOW, FakeFoldersActions

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
FILE = FolderSide(kind=FolderEntryKind.FILE)
DIVERGED = FolderProblem(kind=FolderProblemKind.DIVERGED, detail="", ref="refs/heads/main")
DEFAULT_IGNORES = ("node_modules/", "bin/", ".env")


def folder(activity: FolderActivity, **changes: object) -> FolderState:
    state = FolderState(
        machine_id="build-box",
        local_folder="/home/user/Projects/site",
        server_folder="/home/agents-toolkit/projects/site-1",
        activity=activity,
    )
    return dataclasses.replace(state, **changes)


def conflict(path: str, kind: FolderConflictKind) -> FolderConflict:
    return FolderConflict(path=path, kind=kind, local=FILE, server=FILE)


def test_a_mapping_is_worded_by_its_pause_then_problems_then_conflicts_then_activity() -> None:
    both = conflict("a.txt", FolderConflictKind.BOTH_CREATED)
    problem = FolderProblem(kind=FolderProblemKind.HISTORY, detail="")

    assert folder_states.status(folder(FolderActivity.PAUSED, problems=(problem,)), EN) == FolderStatus(
        "paused: the server is unreachable", StateLevel.CAUTION
    )
    assert folder_states.status(
        folder(FolderActivity.IN_STEP, problems=(problem,), conflicts=(both,)), EN
    ) == FolderStatus("problem", StateLevel.CRITICAL)
    assert folder_states.status(folder(FolderActivity.IN_STEP, conflicts=(both, both, both)), RU) == FolderStatus(
        "3 конфликта", StateLevel.CRITICAL
    )
    assert folder_states.status(
        folder(FolderActivity.IN_STEP, conflicts=(both,), problems=(DIVERGED,)), EN
    ) == FolderStatus("2 conflicts", StateLevel.CRITICAL)
    assert folder_states.status(folder(FolderActivity.IN_STEP), EN) == FolderStatus("in step", StateLevel.NORMAL)
    assert folder_states.status(
        folder(FolderActivity.PREPARING, preparing=FolderPreparation.HISTORY), EN
    ) == FolderStatus("sending the history", StateLevel.BUSY)


def test_a_pass_s_progress_reads_as_files_and_sizes_and_as_a_fraction() -> None:
    progress = FolderProgress(files=120, bytes=3_400_000, total_files=300, total_bytes=12_000_000)

    assert (
        folder_states.status(folder(FolderActivity.FIRST_PASS, progress=progress), EN).text
        == "copying: files: 120 of 300 · 3.4 MB of 12 MB"
    )
    percent = folder_states.percent(progress)
    assert percent is not None
    assert round(percent, 2) == 28.33
    assert folder_states.percent(FolderProgress(files=120, bytes=0, total_files=300)) == 40
    assert folder_states.percent(FolderProgress(files=120, bytes=0)) is None
    assert folder_states.progress(FolderProgress(files=120, bytes=0), EN) == "files: 120"
    download = FolderProgress(files=0, bytes=12_500_000, total_bytes=97_000_000)
    preparing = folder(FolderActivity.PREPARING, preparing=FolderPreparation.DOWNLOAD, progress=download)
    assert folder_states.preparing_text(preparing, RU) == "загрузка Mutagen: 12,5 МБ из 97 МБ"


def test_own_patterns_read_one_a_line_and_the_first_that_does_not_read_is_named() -> None:
    patterns = ignore_lines.patterns(" .env \n\n*.log\n.env\n!keep.log")

    assert patterns == (".env", "*.log", "!keep.log")
    assert ignore_lines.first_invalid(patterns) is None
    assert ignore_lines.first_invalid(("ok", "[unclosed", "!")) == "[unclosed"
    assert ignore_lines.text((".env", "*.log")) == ".env\n*.log"


def test_the_review_recommends_lf_unless_uncommitted_changes_refuse_it() -> None:
    review = FolderReview(
        machine_id="build-box",
        local_folder="/home/user/Projects/site",
        repository=True,
        crlf=CrlfFacts(files=412, uncommitted=False),
    )
    blocked = dataclasses.replace(review, crlf=CrlfFacts(files=412, uncommitted=True))

    recommended = FolderReviewViewModel(review, "build box", True, EN)
    refused = FolderReviewViewModel(blocked, "build box", True, EN)
    refused.choose_lf()

    assert recommended.line_endings is LineEndingChoice.LF
    assert refused.line_endings is LineEndingChoice.CRLF
    assert refused.lf_blocked
    assert recommended.confirm_text == "Copy and start"
    assert "412" in recommended.crlf_text


def test_the_review_s_answers_carry_the_typed_patterns_and_refuse_one_that_does_not_read() -> None:
    plain = FolderReview(
        machine_id="build-box", local_folder="/home/user/Projects/notes", repository=False, ignores=DEFAULT_IGNORES
    )
    review = FolderReviewViewModel(plain, "build box", False, EN)
    confirmed: list[FolderAnswers] = []
    review.confirmed.connect(confirmed.append)

    assert review.own_patterns == "node_modules/\nbin/\n.env"
    review.own_patterns = ".env\n[broken"
    review.confirm()
    assert confirmed == []
    assert review.error == "Not a pattern: [broken"

    review.own_patterns = ".env\nbuild/"
    assert review.error is None
    review.confirm()
    assert confirmed == [FolderAnswers(ignores=(".env", "build/"), line_endings=LineEndingChoice.NONE)]
    assert review.confirm_text == "Copy"


def test_the_review_says_more_at_200_paths_and_cancel_gives_nothing() -> None:
    many = tuple(f"build/{i}/" for i in range(200))
    review = FolderReviewViewModel(
        FolderReview(
            machine_id="build-box", local_folder="/home/user/Projects/site", repository=True, ignored_now=many
        ),
        "build box",
        True,
        EN,
    )
    cancelled: list[None] = []
    review.cancelled.connect(lambda: cancelled.append(None))

    assert review.ignored_now_text.endswith("\n" + EN.format_with(EN.review_ignored_more, 200))
    assert review.git_rules_text == EN.git_rules_none
    review.cancel()
    assert cancelled == [None]


def test_the_details_list_conflicts_and_diverged_branches_and_resolve_each_by_its_key() -> None:
    async def scenario() -> None:
        actions = FakeFoldersActions()
        details = FolderDetailsViewModel(actions, EN)
        readme = conflict("README.md", FolderConflictKind.BOTH_CHANGED)
        halted = FolderProblem(kind=FolderProblemKind.HALTED, detail="root emptied")

        details.show(folder(FolderActivity.IN_STEP, conflicts=(readme,), problems=(DIVERGED, halted)), EN, NOW)
        details.keep_server(details.conflicts[0].key)
        details.keep_local(details.conflicts[1].key)

        assert [row.id for row in details.conflicts] == ["conflict:README.md", "diverged:refs/heads/main"]
        assert details.conflicts[1].text.startswith("main moved on both sides")
        assert [row.text for row in details.problems] == [EN.text("FolderProblemHalted")]
        assert [row.id for row in details.problems] == ["folder-problem:Halted"]
        assert actions.resolved == [
            FolderResolution(keep=FolderKeep.SERVER, path="README.md"),
            FolderResolution(keep=FolderKeep.LOCAL, ref="refs/heads/main"),
        ]

    asyncio.run(scenario())


def test_typed_patterns_survive_an_update_and_a_save_checks_them_first() -> None:
    async def scenario() -> None:
        actions = FakeFoldersActions()
        details = FolderDetailsViewModel(actions, EN)
        state = folder(FolderActivity.IN_STEP, ignores=(".env",))
        details.show(state, EN, NOW)

        details.ignores = ".env\n*.tmp"
        details.show(dataclasses.replace(state, activity=FolderActivity.SYNCING), EN, NOW)
        assert details.ignores == ".env\n*.tmp"
        assert details.ignores_changed

        assert details.ignores_summary == "Own patterns: 1"
        details.ignores = "[x"
        assert not await details.save_ignores_async()
        assert details.ignores_error == "Not a pattern: [x"
        assert actions.saved == []

        details.ignores = ".env\n*.tmp"
        assert await details.save_ignores_async()
        assert actions.saved == [(".env", "*.tmp")]

        details.ignores = "dist/"
        details.reset_ignores()
        assert details.ignores == ".env" and details.ignores_error is None

    asyncio.run(scenario())


def test_the_details_facts_name_the_copy_line_endings_and_the_last_exchange() -> None:
    async def scenario() -> None:
        actions = FakeFoldersActions()
        details = FolderDetailsViewModel(actions, EN)
        state = folder(FolderActivity.IN_STEP, line_endings=LineEndingChoice.LF, exchanged_at=NOW, repository=True)

        details.show(state, EN, NOW)
        details.exchange()
        details.open_local()
        details.unmap()

        assert details.facts.split("\n")[:2] == ["/home/agents-toolkit/projects/site-1", EN.line_endings_lf]
        assert len(details.facts.split("\n")) == 3
        assert details.has_git_rules
        assert (actions.exchanged, actions.unmapped) == ([state], [state])
        assert actions.opened == ["/home/user/Projects/site"]
        details.show(None, EN, NOW)
        assert not details.has_folder
        assert details.conflicts == ()

    asyncio.run(scenario())
