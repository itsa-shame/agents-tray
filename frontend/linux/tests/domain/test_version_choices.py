"""The versions page's drafted choices (Domain.Tests/Config/Draft/VersionChoicesTests.cs)."""

from __future__ import annotations

import dataclasses

from agents_toolkit.domain import config, draft, version_choices, version_prefs
from agents_toolkit.protocol.models import AgentKind, AgentVersionPref, VersionChoices

NATIVE = "/home/user/.local/bin/claude"
NPM = "/home/user/.npm-global/bin/claude"

SAVED = dataclasses.replace(
    config.defaults("/home/user"),
    versions=version_prefs.with_pref(
        version_prefs.NONE, AgentKind.CLAUDE, AgentVersionPref(install=NATIVE, pinned="2.1.330")
    ),
)


def test_a_chosen_install_is_saved_with_the_pinned_version_kept() -> None:
    changed = dataclasses.replace(
        draft.NONE, versions=version_choices.with_install(version_choices.NONE, AgentKind.CLAUDE, NPM)
    )

    applied = draft.apply_to(draft.against(changed, SAVED, None), SAVED)

    assert version_prefs.pref_for(applied.versions, AgentKind.CLAUDE) == AgentVersionPref(install=NPM, pinned="2.1.330")


def test_choosing_the_saved_install_again_is_no_change_but_a_freeze_stays() -> None:
    chosen = version_choices.with_install(version_choices.NONE, AgentKind.CLAUDE, NATIVE)
    changed = dataclasses.replace(draft.NONE, versions=version_choices.with_freeze(chosen, AgentKind.CODEX, True))

    left = draft.against(changed, SAVED, None)

    assert version_choices.equals(
        left.versions, version_choices.with_freeze(version_choices.NONE, AgentKind.CODEX, True)
    )
    assert draft.is_empty(draft.against(dataclasses.replace(changed, versions=chosen), SAVED, None))


def test_choices_compare_by_value_and_can_be_taken_back() -> None:
    one = version_choices.with_install(
        version_choices.with_freeze(version_choices.NONE, AgentKind.ANTIGRAVITY, False), AgentKind.CODEX, NPM
    )
    same = version_choices.with_freeze(
        version_choices.with_install(version_choices.NONE, AgentKind.CODEX, NPM), AgentKind.ANTIGRAVITY, False
    )

    assert version_choices.equals(one, same)
    taken_back = version_choices.without_freeze(
        version_choices.without_install(one, AgentKind.CODEX), AgentKind.ANTIGRAVITY
    )
    assert version_choices.equals(taken_back, version_choices.NONE)
    assert version_choices.is_empty(version_choices.NONE)
    assert version_choices.freeze_of(one, AgentKind.ANTIGRAVITY) is False
    assert version_choices.freeze_of(one, AgentKind.CLAUDE) is None
    assert version_choices.install_of(one, AgentKind.CODEX) == NPM


def test_wire_choices_without_mappings_read_as_empty() -> None:
    wire = VersionChoices(installs=None, freezes=None)

    assert version_choices.is_empty(wire)
    assert version_choices.equals(wire, version_choices.NONE)
    assert not version_choices.equals(wire, None)
    assert (
        version_choices.install_of(version_choices.with_install(wire, AgentKind.CLAUDE, NPM), AgentKind.CLAUDE) == NPM
    )


def test_a_saved_install_compares_case_aside() -> None:
    upper = version_choices.with_install(version_choices.NONE, AgentKind.CLAUDE, NATIVE.upper())

    assert version_choices.against(upper, SAVED.versions) is None
