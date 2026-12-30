"""The session history's pinned and hidden project folders (Domain/Config/HistoryFolders.cs).

A pinned folder's tab comes right after "All", in pin order, and stays without matches; a hidden folder leaves the
history with its sessions. A folder is pinned or hidden, never both. Folders compare without a trailing separator and
case aside (StringComparer.OrdinalIgnoreCase). The wire's `HistoryFolders` may carry None for an empty list; every
function here reads None as empty and returns tuples. Compare two values with `equals` (pin order counts, hidden
order does not), not with `==`.
"""

from __future__ import annotations

from collections.abc import Iterable

from agents_toolkit.domain.text import distinct_ignore_case, fold
from agents_toolkit.protocol.models import HistoryFolders

MAX_FOLDERS = 100
"""More folders than this in the settings are ignored."""

NONE = HistoryFolders(pinned=(), hidden=())


def create(pinned: Iterable[str], hidden: Iterable[str]) -> HistoryFolders:
    """The C# constructor: each folder once by its key, at most MAX_FOLDERS of each, a pinned folder not hidden."""
    pinned_keys = distinct_ignore_case([key(folder) for folder in pinned])[:MAX_FOLDERS]
    pinned_folds = {fold(folder) for folder in pinned_keys}
    hidden_keys = [
        folder
        for folder in distinct_ignore_case([key(folder) for folder in hidden])
        if fold(folder) not in pinned_folds
    ][:MAX_FOLDERS]
    return HistoryFolders(pinned=tuple(pinned_keys), hidden=tuple(hidden_keys))


def pinned_of(folders: HistoryFolders) -> tuple[str, ...]:
    """HistoryFolders.Pinned: the pinned folders, in pin order."""
    return folders.pinned or ()


def hidden_of(folders: HistoryFolders) -> tuple[str, ...]:
    """HistoryFolders.Hidden."""
    return folders.hidden or ()


def is_empty(folders: HistoryFolders) -> bool:
    return not pinned_of(folders) and not hidden_of(folders)


def equals(first: HistoryFolders | None, second: HistoryFolders | None) -> bool:
    """C#'s value equality: the same pinned folders in the same order and the same hidden ones in any order, case
    aside. Two Nones are equal."""
    if first is None or second is None:
        return first is None and second is None
    first_pinned, second_pinned = pinned_of(first), pinned_of(second)
    first_hidden, second_hidden = hidden_of(first), hidden_of(second)
    second_hidden_folds = {fold(folder) for folder in second_hidden}
    return (
        len(first_pinned) == len(second_pinned)
        and all(fold(one) == fold(other) for one, other in zip(first_pinned, second_pinned, strict=True))
        and len(first_hidden) == len(second_hidden)
        and all(fold(folder) in second_hidden_folds for folder in first_hidden)
    )


def key(folder: str) -> str:
    """A folder without a trailing separator, so "/home/user/site/" and "/home/user/site" are one folder."""
    trimmed = folder.rstrip("\\/")
    return trimmed if trimmed else folder


def same(first: str, second: str) -> bool:
    return fold(key(first)) == fold(key(second))


def is_pinned(folders: HistoryFolders, folder: str) -> bool:
    return any(same(pinned, folder) for pinned in pinned_of(folders))


def is_hidden(folders: HistoryFolders, folder: str) -> bool:
    return any(same(hidden, folder) for hidden in hidden_of(folders))


def pin(folders: HistoryFolders, folder: str) -> HistoryFolders:
    """Pinned after the others (a hidden folder is shown again)."""
    return create([*pinned_of(folders), folder], _without(hidden_of(folders), folder))


def unpin(folders: HistoryFolders, folder: str) -> HistoryFolders:
    return create(_without(pinned_of(folders), folder), hidden_of(folders))


def hide(folders: HistoryFolders, folder: str) -> HistoryFolders:
    """Hidden (a pinned folder is unpinned)."""
    return create(_without(pinned_of(folders), folder), [*hidden_of(folders), folder])


def show(folders: HistoryFolders, folder: str) -> HistoryFolders:
    return create(pinned_of(folders), _without(hidden_of(folders), folder))


def _without(folders: Iterable[str], folder: str) -> list[str]:
    return [item for item in folders if not same(item, folder)]
