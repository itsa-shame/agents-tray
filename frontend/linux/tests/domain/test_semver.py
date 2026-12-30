"""Agents' versions (Domain.Tests/Versions/SemanticVersionTests.cs)."""

from __future__ import annotations

import pytest

from agents_toolkit.domain import semver
from agents_toolkit.domain.semver import SemanticVersion


@pytest.mark.parametrize(
    ("text", "major", "minor", "patch", "pre"),
    [
        ("2.1.332", 2, 1, 332, ""),
        ("v0.171.0", 0, 171, 0, ""),
        ("rust-v0.172.0", 0, 172, 0, ""),
        ("0.172.0-alpha.3", 0, 172, 0, "alpha.3"),
        ("1.5.18", 1, 5, 18, ""),
    ],
)
def test_parses_release_and_prerelease_versions(text: str, major: int, minor: int, patch: int, pre: str) -> None:
    version = semver.parse(text)

    assert version is not None
    assert (version.major, version.minor, version.patch, version.prerelease) == (major, minor, patch, pre)


@pytest.mark.parametrize("text", ["", "latest", "2.1", "2.1.x", "0.171.0-win32-x64-"])
def test_rejects_what_is_not_a_version(text: str) -> None:
    assert semver.parse(text) is None


def test_orders_by_numbers_and_puts_a_prerelease_before_its_release() -> None:
    parsed = [semver.parse(text) for text in ["2.1.330", "2.1.4", "2.1.332-beta.1", "2.1.332", "10.0.0"]]
    versions = [version for version in parsed if version is not None]

    assert [str(version) for version in sorted(versions)] == ["2.1.4", "2.1.330", "2.1.332-beta.1", "2.1.332", "10.0.0"]


@pytest.mark.parametrize(
    ("output", "expected"),
    [
        ("2.1.332 (Claude Code)", "2.1.332"),
        ("codex-cli 0.171.0", "0.171.0"),
        ("1.5.18\n", "1.5.18"),
        ("agy version 1.5.19-rc.1 (abc)", "1.5.19-rc.1"),
        ("2.1.332.0", "2.1.332"),
    ],
)
def test_finds_the_version_in_a_tool_s_output(output: str, expected: str) -> None:
    assert str(semver.find(output)) == expected


def test_nothing_in_the_output_is_none() -> None:
    assert semver.find("command not found") is None
    assert semver.find(None) is None
    assert semver.parse(None) is None


def test_a_release_has_no_prerelease_part() -> None:
    release = semver.parse("0.171.0")
    prerelease = semver.parse("0.171.0-alpha.1")

    assert release is not None
    assert release.is_release
    assert prerelease is not None
    assert not prerelease.is_release


def test_prereleases_compare_by_their_text_and_digits_of_other_scripts_are_no_version() -> None:
    alpha = SemanticVersion(major=1, minor=0, patch=0, prerelease="alpha")
    beta = SemanticVersion(major=1, minor=0, patch=0, prerelease="beta")

    assert alpha < beta
    assert alpha <= beta
    assert beta > alpha
    assert beta >= alpha
    assert alpha.compare_to(SemanticVersion(major=1, minor=0, patch=0, prerelease="alpha")) == 0
    assert semver.parse(" 1.2.3 ") == SemanticVersion(major=1, minor=2, patch=3)
    assert semver.parse("1.2." + chr(0x663)) is None
