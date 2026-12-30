"""What the session search shows (UI/Components/History/Models/SearchResults.cs, SearchTab.cs)."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.protocol.models import RecentSession


@dataclass(frozen=True, slots=True)
class SearchTab:
    """A tab of the session search: every folder (`folder` None) or one project folder.

    count: sessions in the tab that match the query.
    is_pinned: the folder is pinned (config `history`): its tab comes right after "All" and stays without matches.
    """

    folder: str | None
    label: str
    count: int
    is_selected: bool
    is_pinned: bool = False


@dataclass(frozen=True, slots=True)
class SearchResults:
    """What the session search shows for a query, a tab and a page.

    results: the selected tab's matches on the page, newest first.
    total: every match of the selected tab.
    page: the page shown (0-based; a page past the end shows the last).
    """

    tabs: tuple[SearchTab, ...]
    results: tuple[RecentSession, ...]
    total: int
    page: int = 0
    page_count: int = 1
