"""POSIX shell quoting: one single-quoted word per value, so nothing in it is interpreted
(Domain/Processes/ShellQuote.cs)."""

from __future__ import annotations

from collections.abc import Iterable


def posix(value: str) -> str:
    return "'" + value.replace("'", "'\\''") + "'"


def join(values: Iterable[str]) -> str:
    return " ".join(posix(value) for value in values)
