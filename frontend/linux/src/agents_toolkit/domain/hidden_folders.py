"""The folders left out of "New agent in" (Domain/Config/HiddenFolders.cs): AppConfig.hidden_folders as a tuple.

They are left out of the card's folder menu, the tray's submenu and the default folder's choices, and shown unticked
in Settings › Launch › Folders; the default folder itself is never left out. Folders compare without a trailing
separator and case aside (as the history's folders); at most MAX_FOLDERS are kept.
"""

from __future__ import annotations

from collections.abc import Iterable

from agents_toolkit.domain import history
from agents_toolkit.domain.text import fold

MAX_FOLDERS = 200


def create(folders: Iterable[str]) -> tuple[str, ...]:
    """HiddenFolders' constructor: each folder by its key, once, case aside, the first MAX_FOLDERS."""
    seen: set[str] = set()
    kept: list[str] = []
    for folder in folders:
        folder_key = history.key(folder)
        if fold(folder_key) in seen:
            continue
        seen.add(fold(folder_key))
        kept.append(folder_key)
    return tuple(kept[:MAX_FOLDERS])


def contains(hidden: Iterable[str], folder: str) -> bool:
    return any(history.same(item, folder) for item in hidden)


def hide(hidden: tuple[str, ...], folder: str) -> tuple[str, ...]:
    return hidden if contains(hidden, folder) else create([*hidden, folder])


def show(hidden: tuple[str, ...], folder: str) -> tuple[str, ...]:
    return tuple(item for item in hidden if not history.same(item, folder)) if contains(hidden, folder) else hidden


def equals(first: Iterable[str], second: Iterable[str]) -> bool:
    """By value, order and case aside."""
    first_keys = {fold(history.key(folder)) for folder in first}
    second_keys = {fold(history.key(folder)) for folder in second}
    return first_keys == second_keys
