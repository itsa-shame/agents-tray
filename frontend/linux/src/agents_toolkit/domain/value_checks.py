"""The checks a value read back from storage passes before it becomes part of an item (Domain/ValueChecks.cs).

`full_path` follows Path.IsPathFullyQualified on Linux, where the client runs: a path that starts with "/".
"""

from __future__ import annotations

from agents_toolkit.domain.text import cut as cut_text
from agents_toolkit.domain.text import trim, utf16_length

MAX_FOLDER_LENGTH = 1024
MAX_TERMINAL_APP_LENGTH = 260


def full_path(folder: str | None) -> str | None:
    """The folder when it is a full path of a sane length; else None."""
    if folder is None or not 0 < utf16_length(folder) <= MAX_FOLDER_LENGTH:
        return None
    return folder if folder.startswith("/") else None


def trimmed(text: str | None, max_length: int) -> str | None:
    """The text trimmed, when something is left within `max_length`; else None."""
    if text is None:
        return None
    value = trim(text)
    return value if 0 < utf16_length(value) <= max_length else None


def cut(text: str | None, max_length: int) -> str | None:
    """The text trimmed and cut to `max_length`; None when nothing is left."""
    if text is None:
        return None
    value = trim(text)
    return cut_text(value, max_length) if value else None
