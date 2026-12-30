"""Settings › Launch › Folders' table (SettingsViewModel.Folders.cs; LaunchFolderSortsTests.cs)."""

from __future__ import annotations

from datetime import UTC, datetime, timedelta

from agents_toolkit.presentation.settings import launch_folder_sorts
from agents_toolkit.presentation.settings.launch_folder_sorts import LaunchFolderSort
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.rows import LaunchFolderRow
from presentation.settings.settings_fakes import open_settings, run, saved_config, show

HOME = "/home/user"
SITE = "/home/user/projects/site"
SHOP = "/home/user/projects/shop"
OLD = "/home/user/old"
NOW = datetime.now(UTC)


def test_the_table_lists_the_default_the_recent_and_the_hidden_folders() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, saved_config(pinned_folder=SITE, hidden_folders=(OLD,)))
        view_model = opened.view_model
        view_model.select_page(SettingsPageId.FOLDERS)
        view_model.set_launch_folders((SHOP, SITE), {SHOP: NOW - timedelta(hours=2)})

        rows = view_model.launch_folder_rows
        assert [(row.folder, row.is_default, row.is_shown) for row in rows] == [
            (SITE, True, True),
            (SHOP, False, True),
            (OLD, False, False),
        ]
        assert rows[1].last_used_text == "2h ago"
        assert rows[0].last_used_text == "—"

        view_model.toggle_launch_folder(SITE)
        view_model.toggle_launch_folder(SHOP)
        view_model.toggle_launch_folder(OLD)
        # Shown again, a folder known only as hidden leaves the table (FolderChoices.Known, as on Windows).
        assert [(row.folder, row.is_shown) for row in view_model.launch_folder_rows] == [(SITE, True), (SHOP, False)]
        view_model.apply_draft()
        assert opened.actions.applied[-1].hidden == (SHOP,)

    run(scenario)


def test_the_search_and_the_headers_narrow_and_order_the_table() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, saved_config(pinned_folder=SITE))
        view_model = opened.view_model
        view_model.set_launch_folders((SHOP, HOME), {})

        view_model.sort_launch_folders_by_folder()
        assert [row.folder for row in view_model.launch_folder_rows] == [HOME, SHOP, SITE]
        assert view_model.folder_column_text.endswith("▲")
        view_model.sort_launch_folders_by_folder()
        assert view_model.folder_column_text.endswith("▼")

        view_model.set_launch_folder_filter("NOTHING")
        assert view_model.has_no_launch_folder_match and not view_model.has_launch_folder_rows
        view_model.set_launch_folder_filter("PROJECTS")
        assert [row.folder for row in view_model.launch_folder_rows] == [SITE, SHOP]

    run(scenario)


def _row(folder: str, used: datetime | None) -> LaunchFolderRow:
    return LaunchFolderRow(folder=folder, is_default=False, is_shown=True, last_used=used, last_used_text="")


def test_the_use_orders_keep_folders_without_a_use_last_in_the_menu_s_order() -> None:
    rows = (_row("a", None), _row("b", NOW - timedelta(days=1)), _row("c", None), _row("d", NOW))

    newest = launch_folder_sorts.apply(rows, LaunchFolderSort.USED_NEWEST)
    oldest = launch_folder_sorts.apply(rows, LaunchFolderSort.USED_OLDEST)

    assert [row.folder for row in newest] == ["d", "b", "a", "c"]
    assert [row.folder for row in oldest] == ["b", "d", "a", "c"]
    assert [row.folder for row in launch_folder_sorts.apply(rows, LaunchFolderSort.RECENT)] == ["a", "b", "c", "d"]
