"""Remote agents' kinds each have their own words in both languages: the backend sends kinds, never prose (the Windows
client's RemoteTextsTests.cs)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.text_folders import ref_name
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    AgentKind,
    ExistingInstall,
    ExistingInstallKind,
    FolderConflictKind,
    FolderProblem,
    FolderProblemKind,
    FolderRefusal,
    Language,
    MachineConnectionState,
    ServerProblem,
    SetupFailureReason,
    SetupStep,
)

LANGUAGES = (Language.EN, Language.RU)


@pytest.mark.parametrize("language", LANGUAGES)
def test_every_setup_failure_has_its_own_text_with_what_to_do(language: Language) -> None:
    texts = texts_for(language)
    words = [texts.failure_text(reason) for reason in SetupFailureReason]

    assert all(text.strip() for text in words)
    assert len(set(words)) == len(words)
    assert len(words) == 30


@pytest.mark.parametrize("language", LANGUAGES)
def test_every_connection_problem_and_state_is_worded(language: Language) -> None:
    texts = texts_for(language)
    problems = [
        texts.server_problem_text(problem, "0.9.0+old")
        for problem in ServerProblem
        if problem is not ServerProblem.OTHER_PROTOCOL
    ]

    assert len(set(problems)) == len(problems)
    assert texts.server_problem_text(ServerProblem.OTHER_BUILD, "x") == texts.server_problem_text(
        ServerProblem.OTHER_PROTOCOL, "x"
    )
    states = {texts.connection_state(state) for state in MachineConnectionState} | {texts.connection_state(None)}
    assert len(states) == 5


@pytest.mark.parametrize("language", LANGUAGES)
def test_every_folder_problem_conflict_and_refusal_is_worded(language: Language) -> None:
    texts = texts_for(language)
    problems = [
        texts.folder_problem_text(FolderProblem(kind=kind, detail="", path="a.txt", ref="refs/heads/main"))
        for kind in FolderProblemKind
    ]
    conflicts = [texts.conflict_text(kind) for kind in FolderConflictKind]
    refusals = [texts.refusal_text(reason, "detail") for reason in FolderRefusal]

    assert len(set(problems)) == len(problems)
    assert len(set(conflicts)) == len(conflicts)
    assert len(set(refusals)) == len(refusals)
    assert any("a.txt" in text for text in problems)


@pytest.mark.parametrize("language", LANGUAGES)
def test_every_step_and_existing_install_kind_is_named(language: Language) -> None:
    texts = texts_for(language)
    steps = [texts.step_name(step, AgentKind.CODEX) for step in SetupStep]
    kinds = [
        texts.existing_text(ExistingInstall(kind=kind, build="0.9.0", user_created=True, packages_added=()), "0.10.0")
        for kind in ExistingInstallKind
    ]

    assert len(set(steps)) == len(steps)
    assert len(set(kinds)) == len(kinds)
    assert any("Codex" in step for step in steps)


def test_the_conflict_count_follows_each_language_s_plurals() -> None:
    assert texts_for(Language.EN).conflict_count(1) == "1 conflict"
    assert texts_for(Language.EN).conflict_count(2) == "2 conflicts"
    assert texts_for(Language.RU).conflict_count(1) == "1 конфликт"
    assert texts_for(Language.RU).conflict_count(3) == "3 конфликта"
    assert texts_for(Language.RU).conflict_count(5) == "5 конфликтов"


@pytest.mark.parametrize(
    ("count", "language", "text"),
    [
        (950, Language.EN, "950 B"),
        (1_500, Language.EN, "1.5 KB"),
        (12_400_000, Language.EN, "12.4 MB"),
        (250_000_000, Language.EN, "250 MB"),
        (1_230_000_000, Language.RU, "1,2 ГБ"),
    ],
)
def test_a_size_reads_in_decimal_units(count: int, language: Language, text: str) -> None:
    assert formatting.size(count, language) == text


def test_a_ref_reads_as_people_name_it() -> None:
    assert ref_name("refs/heads/main") == "main"
    assert ref_name("refs/tags/v1.0") == "v1.0"
    assert ref_name("HEAD") == "HEAD"
    assert ref_name(None) == "?"
