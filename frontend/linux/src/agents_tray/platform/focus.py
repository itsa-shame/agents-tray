"""Bringing a session's terminal forward under Hyprland (Core/Services/Launch/Focus/LinuxSessionFocus.cs).

The window that hosts the session belongs to one of the agent process's ancestors (the terminal emulator); hyprctl lists
the windows with their pids and focuses one by pid. Other desktops offer no portable way to raise another app's window.
"""

from __future__ import annotations

import json
import os
import subprocess
from collections.abc import Callable, Sequence
from typing import cast

HYPRLAND_VARIABLE = "HYPRLAND_INSTANCE_SIGNATURE"
_MAX_DEPTH = 32
_INT_MAX = 2**31 - 1
_TIMEOUT = 5.0

type Runner = Callable[[Sequence[str]], tuple[bool, str]]


def window_pids(text: str) -> set[int]:
    """The pids of the windows in `hyprctl clients -j`."""
    try:
        document: object = json.loads(text)
    except ValueError:
        return set()
    if not isinstance(document, list):
        return set()
    pids: set[int] = set()
    for window in cast(list[object], document):
        pid = cast(dict[str, object], window).get("pid") if isinstance(window, dict) else None
        if isinstance(pid, int) and not isinstance(pid, bool) and 0 < pid <= _INT_MAX:
            pids.add(pid)
    return pids


def parent_from_stat(stat: str) -> int | None:
    """The parent pid from /proc/<pid>/stat ("pid (comm) state ppid …"; comm may hold spaces and parentheses)."""
    close = stat.rfind(")")
    if close < 0:
        return None
    fields = stat[close + 1 :].split()
    if len(fields) > 1 and fields[1].isdigit() and int(fields[1]) > 0:
        return int(fields[1])
    return None


def window_owner(pid: int, pids: set[int], parent_of: Callable[[int], int | None]) -> int | None:
    """The nearest ancestor of `pid` (or the pid itself) that owns a window."""
    current = pid
    for _ in range(_MAX_DEPTH):
        if current in pids:
            return current
        parent = parent_of(current)
        if parent is None or parent <= 1 or parent == current:
            return None
        current = parent
    return None


def read_parent(pid: int) -> int | None:
    try:
        with open(f"/proc/{pid}/stat", encoding="utf-8", errors="replace") as stat:
            return parent_from_stat(stat.read())
    except OSError:
        return None


def run_command(command: Sequence[str]) -> tuple[bool, str]:
    try:
        done = subprocess.run(list(command), capture_output=True, text=True, timeout=_TIMEOUT, check=False)
    except (OSError, subprocess.SubprocessError):
        return False, ""
    return done.returncode == 0, done.stdout


def focus(pid: int, runner: Runner = run_command, parent_of: Callable[[int], int | None] = read_parent) -> bool:
    """Focuses the session's terminal window; False when it is not found or Hyprland refused."""
    listed, output = runner(["hyprctl", "clients", "-j"])
    owner = window_owner(pid, window_pids(output), parent_of) if listed else None
    if owner is None:
        return False
    focused, answer = runner(["hyprctl", "dispatch", "focuswindow", f"pid:{owner}"])
    return focused and answer.strip() in ("ok", "")


def focus_session(pid: int) -> bool:
    """What the shell calls: only under Hyprland."""
    return bool(os.environ.get(HYPRLAND_VARIABLE)) and focus(pid)
