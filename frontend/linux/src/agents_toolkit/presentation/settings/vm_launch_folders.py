"""Settings › Launch › Folders under the default folder (UI/Components/Settings/ViewModels/
SettingsViewModel.Folders.cs).

A table of the folders "New agent in" knows (the default one, the last and the recent ones, the hidden ones), each with
a check box to show it there (the default one always shown), narrowed by a search and sorted by its folder or its last
use (a header's click, again to reverse). Drafted like the other pages; the card's folder menu hides one at once.
"""

from __future__ import annotations

import dataclasses
from collections.abc import Mapping, Sequence
from datetime import UTC, datetime

from agents_toolkit.domain import draft as drafts
from agents_toolkit.domain import hidden_folders, history
from agents_toolkit.domain.text import fold
from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.settings import launch_folder_sorts
from agents_toolkit.presentation.settings.launch_folder_sorts import LaunchFolderSort
from agents_toolkit.presentation.settings.rows import LaunchFolderRow
from agents_toolkit.presentation.settings.vm_base import SettingsBase

NO_DATE = "—"


class LaunchFoldersPart(SettingsBase):
    _default_launch_folder: str | None
    _folder_uses: Mapping[str, datetime]
    _launch_folder_filter: str
    _launch_folder_rows: tuple[LaunchFolderRow, ...]
    _launch_folder_sort: LaunchFolderSort
    _recent_launch_folders: tuple[str, ...]

    def _init_launch_folders(self) -> None:
        self._default_launch_folder = None
        self._folder_uses = {}
        self._launch_folder_filter = ""
        self._launch_folder_rows = ()
        self._launch_folder_sort = LaunchFolderSort.RECENT
        self._recent_launch_folders = ()

    @property
    def launch_folder_rows(self) -> tuple[LaunchFolderRow, ...]:
        return self._launch_folder_rows

    @property
    def has_launch_folder_rows(self) -> bool:
        return len(self._launch_folder_rows) > 0

    @property
    def has_no_launch_folder_match(self) -> bool:
        """The search leaves no folder."""
        return not self._launch_folder_rows and bool(self._launch_folder_filter.strip())

    @property
    def launch_folder_filter(self) -> str:
        """The table's search: folders whose path holds it, case aside."""
        return self._launch_folder_filter

    def set_launch_folder_filter(self, text: str) -> None:
        if text == self._launch_folder_filter:
            return
        self._launch_folder_filter = text
        self.changed("launch_folder_filter")
        self._update_launch_folders()

    @property
    def folder_column_text(self) -> str:
        """The folder column's header with its sort mark (▲ or ▼ while the table is sorted by it)."""
        mark = {LaunchFolderSort.FOLDER_ASCENDING: "▲", LaunchFolderSort.FOLDER_DESCENDING: "▼"}
        return f"{self._t.column_folder} {mark.get(self._launch_folder_sort, '')}".rstrip()

    @property
    def use_column_text(self) -> str:
        """The last-use column's header with its sort mark (▼ newest first, ▲ oldest first)."""
        mark = {LaunchFolderSort.USED_NEWEST: "▼", LaunchFolderSort.USED_OLDEST: "▲"}
        return f"{self._t.column_last_used} {mark.get(self._launch_folder_sort, '')}".rstrip()

    def sort_launch_folders_by_folder(self) -> None:
        ascending = self._launch_folder_sort is LaunchFolderSort.FOLDER_ASCENDING
        self._sort_launch_folders(
            LaunchFolderSort.FOLDER_DESCENDING if ascending else LaunchFolderSort.FOLDER_ASCENDING
        )

    def sort_launch_folders_by_use(self) -> None:
        newest = self._launch_folder_sort is LaunchFolderSort.USED_NEWEST
        self._sort_launch_folders(LaunchFolderSort.USED_OLDEST if newest else LaunchFolderSort.USED_NEWEST)

    def toggle_launch_folder(self, folder: str) -> None:
        """A row's check box: shows or hides the folder in "New agent in" (the default folder stays shown)."""
        if drafts.same_folder(folder, self._default_launch_folder):
            return
        shown = self._shown_hidden_folders
        changed = (
            hidden_folders.show(shown, folder)
            if hidden_folders.contains(shown, folder)
            else hidden_folders.hide(shown, folder)
        )
        self._change(lambda draft: dataclasses.replace(draft, hidden=changed))

    def set_launch_folders(self, recent: Sequence[str], uses: Mapping[str, datetime]) -> None:
        """The recent folders "New agent in" offers and when an agent last started in each as far as the card knows
        (its recent sessions on this computer), by folder key."""
        same_recent = len(recent) == len(self._recent_launch_folders) and all(
            fold(first) == fold(second) for first, second in zip(recent, self._recent_launch_folders, strict=True)
        )
        if same_recent and dict(uses) == dict(self._folder_uses):
            return
        self._recent_launch_folders = tuple(recent)
        self._folder_uses = {fold(key): at for key, at in uses.items()}
        self._update_launch_folders()

    @property
    def _shown_hidden_folders(self) -> tuple[str, ...]:
        """The hidden folders the page shows: the drafted ones, else the saved ones."""
        if self._draft.hidden is not None:
            return self._draft.hidden
        return self._config.hidden_folders if self._config is not None else ()

    def _sort_launch_folders(self, sort: LaunchFolderSort) -> None:
        self._launch_folder_sort = sort
        self._update_launch_folders()

    def _update_launch_folders(self) -> None:
        saved = self._config
        if saved is None:
            return
        hidden = self._shown_hidden_folders
        pin = self._draft.folder
        config = dataclasses.replace(
            saved, pinned_folder=pin.folder if pin is not None else saved.pinned_folder, hidden_folders=hidden
        )
        known = drafts.known(config, self._recent_launch_folders)
        self._default_launch_folder = known[0] if known else None
        text = fold(self._launch_folder_filter.strip())
        now = datetime.now(UTC)
        rows: list[LaunchFolderRow] = []
        for index, folder in enumerate(known):
            if text and text not in fold(folder):
                continue
            used = self._folder_uses.get(fold(history.key(folder)))
            rows.append(
                LaunchFolderRow(
                    folder=folder,
                    is_default=index == 0,
                    is_shown=index == 0 or not hidden_folders.contains(hidden, folder),
                    last_used=used,
                    last_used_text=self._t.format_with(self._t.ago, formatting.duration(now - used, self._t.language))
                    if used is not None
                    else NO_DATE,
                )
            )
        self._set("launch_folder_rows", launch_folder_sorts.apply(rows, self._launch_folder_sort))
        self.changed("has_launch_folder_rows", "has_no_launch_folder_match", "folder_column_text", "use_column_text")
