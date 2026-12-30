"""A mapping's own patterns as a text box shows them, one a line (the Windows client's
Components/Folders/Helpers/IgnoreLines.cs): the lines read back (blank ones and spaces at the ends left out, each
pattern once, in order), and the first line that is not a pattern Mutagen would read (domain.folders.is_valid_ignore),
so the save can be refused before the backend is asked."""

from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.domain import folders


def text(patterns: Sequence[str]) -> str:
    return "\n".join(patterns)


def patterns(typed: str | None) -> tuple[str, ...]:
    lines = (line.strip() for line in (typed or "").split("\n"))
    return tuple(dict.fromkeys(line for line in lines if line))


def first_invalid(typed: Sequence[str]) -> str | None:
    """The first pattern that does not read; None when every one does."""
    return next((pattern for pattern in typed if not folders.is_valid_ignore(pattern)), None)
