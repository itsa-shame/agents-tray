"""An agent's version, `major.minor.patch` with an optional prerelease (Domain/Versions/SemanticVersion.cs).

Ordered by the numbers, a prerelease before its release; prereleases compare by their text (ordinal). A `v` or
`rust-v` prefix (GitHub tags) is allowed when parsing; a fourth number (Windows file versions, `2.1.332.0`) is dropped
by `find`.
"""

from __future__ import annotations

import re
from dataclasses import dataclass

from agents_toolkit.domain.text import trim

_PRERELEASE = r"(?:-(?P<pre>[0-9A-Za-z]+(?:\.[0-9A-Za-z]+)*))?"
_WHOLE = re.compile(r"^(?:rust-)?v?(?P<major>\d{1,6})\.(?P<minor>\d{1,6})\.(?P<patch>\d{1,6})" + _PRERELEASE + "$")
_INSIDE = re.compile(r"(?<![\d.])(?P<major>\d{1,6})\.(?P<minor>\d{1,6})\.(?P<patch>\d{1,6})" + _PRERELEASE)


@dataclass(frozen=True, slots=True, kw_only=True)
class SemanticVersion:
    major: int
    minor: int
    patch: int
    prerelease: str = ""

    @property
    def is_release(self) -> bool:
        return self.prerelease == ""

    def compare_to(self, other: SemanticVersion) -> int:
        """Below zero when this version is older, zero when the same, above zero when newer."""
        mine = (self.major, self.minor, self.patch)
        theirs = (other.major, other.minor, other.patch)
        if mine != theirs:
            return -1 if mine < theirs else 1
        match (self.is_release, other.is_release):
            case (True, True):
                return 0
            case (True, False):
                return 1
            case (False, True):
                return -1
            case _:
                return _compare(self.prerelease, other.prerelease)

    def __lt__(self, other: SemanticVersion) -> bool:
        return self.compare_to(other) < 0

    def __le__(self, other: SemanticVersion) -> bool:
        return self.compare_to(other) <= 0

    def __gt__(self, other: SemanticVersion) -> bool:
        return self.compare_to(other) > 0

    def __ge__(self, other: SemanticVersion) -> bool:
        return self.compare_to(other) >= 0

    def __str__(self) -> str:
        numbers = f"{self.major}.{self.minor}.{self.patch}"
        return numbers if self.is_release else f"{numbers}-{self.prerelease}"


def parse(text: str | None) -> SemanticVersion | None:
    """The whole text is one version (with an optional tag prefix), else None."""
    if text is None:
        return None
    match = _WHOLE.match(trim(text))
    return _from(match) if match is not None else None


def find(output: str | None) -> SemanticVersion | None:
    """The first version inside a tool's output (`codex-cli 0.171.0`, `2.1.332 (Claude Code)`), else None."""
    if output is None:
        return None
    match = _INSIDE.search(output)
    return _from(match) if match is not None else None


def _from(match: re.Match[str]) -> SemanticVersion | None:
    numbers = (match.group("major"), match.group("minor"), match.group("patch"))
    # int.TryParse with NumberStyles.None takes ASCII digits only; \d also matches other scripts' digits.
    if not all(number.isascii() for number in numbers):
        return None
    major, minor, patch = (int(number) for number in numbers)
    return SemanticVersion(major=major, minor=minor, patch=patch, prerelease=match.group("pre") or "")


def _compare(first: str, second: str) -> int:
    if first == second:
        return 0
    return -1 if first < second else 1
