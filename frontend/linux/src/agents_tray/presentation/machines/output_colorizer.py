"""Colours a run's output line by line (the Windows client's Components/Machines/Helpers/OutputColorizer.cs,
Models/OutputKind.cs): errors, warnings and successes by what the line says, apt's and dpkg's progress faint, addresses
as links. An indented line under an error or a warning is part of it (apt's "Err:" with its "Hash Sum mismatch" and
hashes). Lines come in order; `reset` starts a new text.
"""

from __future__ import annotations

import enum
import re
from dataclasses import dataclass


class OutputKind(enum.Enum):
    PLAIN = "plain"
    """Text as it is: the output's own colour."""
    QUIET = "quiet"
    """Progress nobody needs to read (apt's Get:, Unpacking, Setting up…): faint."""
    ERROR = "error"
    """An error and the indented lines under it (apt's E:, Err: and its hashes)."""
    WARNING = "warning"
    """A warning, or an attempt that failed and is tried again."""
    SUCCESS = "success"
    """What was installed, done, a success the tool reports."""
    LINK = "link"
    """An address inside a line."""


@dataclass(frozen=True, slots=True)
class OutputSpan:
    """A piece of one output line and its colour."""

    text: str
    kind: OutputKind


# apt (E:, Err:N), shells and tools (error:, fatal:, curl: (N)), check marks of failure, apt's hash mismatch.
_ERROR = re.compile(r"^(E:|Err:\d|(error|fatal|failed)\b|curl: \(\d+\)|[✗✘×])|Hash Sum mismatch", re.IGNORECASE)
# apt (W:), warnings, an attempt that failed and is tried again (the setup's "apt-get failed (attempt 1)").
_WARNING = re.compile(r"^(W:|(warning|warn)\b)|\bfailed \(attempt \d+\)", re.IGNORECASE)
# The setup's own "installed: …" and "done.", installers' "✔ … successfully installed".
_SUCCESS = re.compile(r"^(installed:|done\.?$|[✔✓])|\bsuccessfully\b", re.IGNORECASE)
# apt's and dpkg's progress, debconf's notes.
_QUIET = re.compile(
    r"^((Get|Hit|Ign):\d|Reading (package lists|state information|database)|\(Reading database|"
    r"Building dependency tree|Selecting previously unselected|Preparing to unpack|Unpacking |"
    r"Setting up |Processing triggers|Fetched |Need to get |After this operation|debconf: |"
    r"update-alternatives: |Created symlink |Updating certificates|Adding debian:|Running hooks)"
)
_LINK = re.compile(r"https?://[^\s'\"<>)\]]+")


def kind_of(line: str) -> OutputKind:
    """What one line says, on its own."""
    text = line.lstrip()
    if _ERROR.search(text):
        return OutputKind.ERROR
    if _WARNING.search(text):
        return OutputKind.WARNING
    if _SUCCESS.search(text):
        return OutputKind.SUCCESS
    return OutputKind.QUIET if _QUIET.search(text) else OutputKind.PLAIN


class OutputColorizer:
    def __init__(self) -> None:
        self._block = OutputKind.PLAIN

    def reset(self) -> None:
        """A new text: nothing above the next line."""
        self._block = OutputKind.PLAIN

    def next(self, line: str) -> tuple[OutputSpan, ...]:
        """The line's pieces with their colours, after the lines given before it."""
        indented = len(line) > 0 and line[0].isspace()
        under_block = indented and self._block in (OutputKind.ERROR, OutputKind.WARNING)
        kind = self._block if under_block else kind_of(line)
        if not indented:
            self._block = kind
        return (OutputSpan(line, kind),) if kind is OutputKind.QUIET else _with_links(line, kind)

    def peek(self, line: str) -> tuple[OutputSpan, ...]:
        """The pieces of a line that may still grow (the output's last one), without taking it as given."""
        block = self._block
        try:
            return self.next(line)
        finally:
            self._block = block


def _with_links(line: str, kind: OutputKind) -> tuple[OutputSpan, ...]:
    spans: list[OutputSpan] = []
    at = 0
    for link in _LINK.finditer(line):
        if link.start() > at:
            spans.append(OutputSpan(line[at : link.start()], kind))
        spans.append(OutputSpan(link.group(0), OutputKind.LINK))
        at = link.end()
    if at < len(line) or not spans:
        spans.append(OutputSpan(line[at:], kind))
    return tuple(spans)
