"""Searches finished sessions (UI/Components/History/Helpers/SessionSearch.cs).

Every term of the query must appear (case and accents ignored) in the title, the folder, the prompts or the agent's
name. Tabs are the project folders: the pinned ones right after "All" in pin order (shown even without matches), then
the others by their newest session, hidden without matches unless selected. A hidden folder leaves the history with its
sessions. The selected tab's matches come in pages.

C# compares with the invariant culture's IgnoreCase | IgnoreNonSpace; here both sides are decomposed (NFD), stripped of
their non-spacing marks and case-folded. Folders compare as StringComparer.OrdinalIgnoreCase (domain.text.fold), and a
folder's name follows Linux paths (domain.sessions.folder_name_of).
"""

from __future__ import annotations

import re
import unicodedata
from collections.abc import Sequence
from dataclasses import dataclass

from agents_toolkit.domain import agents, history
from agents_toolkit.domain.sessions import folder_name_of
from agents_toolkit.domain.text import fold
from agents_toolkit.presentation.history.models import SearchResults, SearchTab
from agents_toolkit.protocol.models import HistoryFolders, RecentSession

# String.Split((char[]?)null): the characters char.IsWhiteSpace counts (U+001C..U+001F are not among them).
_WHITE_SPACE = re.compile("[\t\n\v\f\r \x85\xa0  -     　]+")
_SEPARATORS = ("\\", "/")


@dataclass(frozen=True, slots=True)
class _FolderTab:
    key: str
    label: str


def terms(query: str | None) -> tuple[str, ...]:
    """The query's words, split on white space; none for an empty or blank query."""
    if query is None:
        return ()
    return tuple(word for word in _WHITE_SPACE.split(query) if word)


def matches(session: RecentSession, query_terms: Sequence[str]) -> bool:
    return all(
        _contains(session.title, term)
        or _contains(session.cwd, term)
        or _contains(session.prompt_text, term)
        or _contains(agents.display_name(session.agent), term)
        for term in query_terms
    )


def view(
    sessions: Sequence[RecentSession],
    query: str | None,
    folder: str | None,
    page_size: int,
    all_label: str,
    page: int = 0,
    folders: HistoryFolders | None = None,
) -> SearchResults:
    """The tabs and the page of matches.

    folder: the selected tab's folder; None selects every folder.
    page_size: results per page. all_label: the label of the tab with every folder. page: the page to show (0-based).
    folders: the pinned and hidden project folders.
    """
    shown_folders = folders if folders is not None else history.NONE
    visible = [session for session in sessions if not history.is_hidden(shown_folders, session.cwd)]
    selected = None if folder is None or history.is_hidden(shown_folders, folder) else history.key(folder)
    selected_fold = None if selected is None else fold(selected)
    query_terms = terms(query)
    found = [session for session in visible if matches(session, query_terms)]
    counts: dict[str, int] = {}
    for session in found:
        key_fold = _fold_key(session.cwd)
        counts[key_fold] = counts.get(key_fold, 0) + 1
    every = _folders(visible)
    pinned = [tab for tab in (_find_tab(every, pin) for pin in history.pinned_of(shown_folders)) if tab is not None]
    tabs = [
        SearchTab(None, all_label, len(found), selected is None),
        *(_tab(tab, counts, selected_fold, pinned=True) for tab in pinned),
        *(
            _tab(tab, counts, selected_fold)
            for tab in every
            if tab not in pinned and (fold(tab.key) in counts or fold(tab.key) == selected_fold)
        ),
    ]
    in_tab = [session for session in found if selected_fold is None or _fold_key(session.cwd) == selected_fold]
    in_tab.sort(key=lambda session: session.last_activity, reverse=True)
    size = max(1, page_size)
    page_count = max(1, (len(in_tab) + size - 1) // size)
    current = min(max(page, 0), page_count - 1)
    return SearchResults(
        tuple(tabs), tuple(in_tab[current * size : current * size + size]), len(in_tab), current, page_count
    )


def _find_tab(tabs: Sequence[_FolderTab], folder: str) -> _FolderTab | None:
    """A pinned folder's tab; None when no session read is in it."""
    wanted = _fold_key(folder)
    return next((tab for tab in tabs if fold(tab.key) == wanted), None)


def _tab(folder: _FolderTab, counts: dict[str, int], selected_fold: str | None, pinned: bool = False) -> SearchTab:
    key_fold = fold(folder.key)
    return SearchTab(folder.key, folder.label, counts.get(key_fold, 0), key_fold == selected_fold, pinned)


def _contains(text: str, term: str) -> bool:
    return _loose(term) in _loose(text)


def _loose(text: str) -> str:
    """The text with case and non-spacing marks (accents, the breve of "й", the diaeresis of "ё") left out."""
    decomposed = unicodedata.normalize("NFD", text)
    return "".join(char for char in decomposed if unicodedata.category(char) != "Mn").casefold()


def _fold_key(folder: str) -> str:
    """A folder's key (no trailing separator, so "/srv/site/" and "/srv/site" are one tab), case aside."""
    return fold(history.key(folder))


def _folders(sessions: Sequence[RecentSession]) -> list[_FolderTab]:
    """Every folder once, by its newest session first. A folder's label is its name, or its parent and name when
    another folder has the same name."""
    keys: dict[str, str] = {}
    newest: dict[str, RecentSession] = {}
    for session in sessions:
        key_fold = _fold_key(session.cwd)
        if key_fold not in keys:
            keys[key_fold] = history.key(session.cwd)
            newest[key_fold] = session
        elif session.last_activity > newest[key_fold].last_activity:
            newest[key_fold] = session
    ordered = sorted(keys, key=lambda key_fold: newest[key_fold].last_activity, reverse=True)
    name_counts: dict[str, int] = {}
    for key_fold in ordered:
        name = fold(folder_name_of(keys[key_fold]))
        name_counts[name] = name_counts.get(name, 0) + 1
    tabs: list[_FolderTab] = []
    for key_fold in ordered:
        key = keys[key_fold]
        name = folder_name_of(key)
        tabs.append(_FolderTab(key, _tail_of(key, name) if name_counts[fold(name)] > 1 else name))
    return tabs


def _tail_of(folder: str, name: str) -> str:
    """The folder's last two segments as the path spells them ("Projects/site", "user/site")."""
    parent_end = len(folder) - len(name) - 1
    if parent_end <= 0:
        return name
    parent_start = max(folder.rfind(separator, 0, parent_end) for separator in _SEPARATORS) + 1
    return folder[parent_start:] if parent_start < parent_end else name
