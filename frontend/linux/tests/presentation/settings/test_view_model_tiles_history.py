"""The tiles page and the history's project folders (SettingsViewModel.Tiles.cs, .History.cs)."""

from __future__ import annotations

from agents_toolkit.domain import history
from agents_toolkit.protocol.models import HistoryFolders, SettingsDraft, TileColor, TileLook, TileMode, ViewChoice
from presentation.settings.settings_fakes import FakeSettingsActions, open_settings, run, saved_config, settle, show

SITE = "/home/user/projects/site"
SHOP = "/home/user/projects/shop"


def test_a_tile_is_hidden_and_shown_again_as_drafted() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert [row.is_shown for row in view_model.tile_rows] == [True, True]
        assert not view_model.can_show_all_tiles

        view_model.toggle_tile("work")
        assert [row.is_shown for row in view_model.tile_rows] == [True, False]
        assert view_model.can_show_all_tiles and view_model.can_apply

        view_model.show_all_tiles()
        assert not view_model.can_show_all_tiles
        assert not view_model.can_apply

    run(scenario)


def test_the_selected_row_s_background_is_picked_under_the_table() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert view_model.has_selected_tile_row
        assert view_model.tile_background_label == "Background of “Main”:"
        assert [swatch.is_checked for swatch in view_model.tile_swatches if swatch.is_none] == [True]

        view_model.select_tile_row("work")
        view_model.choose_tile_color(TileColor.GREEN)

        assert view_model.tile_background_label == "Background of “Work”:"
        assert [row.color for row in view_model.tile_rows] == [TileColor.NONE, TileColor.GREEN]
        assert [swatch.color for swatch in view_model.tile_swatches if swatch.is_checked] == [TileColor.GREEN]
        view_model.apply_draft()
        assert opened.actions.applied == [
            SettingsDraft(tiles={"work": TileLook(hidden=False, color=TileColor.GREEN)}),
        ]

    run(scenario)


def test_the_view_is_drafted_and_by_number_is_the_default() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert [option.value for option in view_model.view_options][:2] == ["auto", TileMode.ROW]
        assert view_model.selected_view == "auto"
        assert view_model.tile_view_tip.startswith("By their number: ")

        view_model.choose_view(TileMode.LIST)

        assert view_model.selected_view == TileMode.LIST
        view_model.apply_draft()
        assert opened.actions.applied == [SettingsDraft(view=ViewChoice(mode=TileMode.LIST))]

    run(scenario)


def test_no_subscriptions_leave_an_empty_tiles_table() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=())

        assert opened.view_model.has_no_tile_rows
        assert not opened.view_model.has_selected_tile_row
        assert opened.view_model.tile_background_label == ""

    run(scenario)


def test_the_history_table_offers_pinned_hidden_known_and_added_folders() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(folder="/home/user/projects/new/"))
        show(opened, saved_config(history=history.create([SITE], [])))
        view_model = opened.view_model
        assert [row.folder for row in view_model.history_rows] == [SITE]

        view_model.set_known_folders([SHOP, SITE.upper()])
        assert [row.folder for row in view_model.history_rows] == [SITE, SHOP]
        view_model.add_history_folder()
        await settle()

        assert [(row.folder, row.is_pinned, row.is_shown) for row in view_model.history_rows] == [
            (SITE, True, True),
            ("/home/user/projects/new", False, True),
            (SHOP, False, True),
        ]
        assert view_model.has_history_rows

    run(scenario)


def test_pinning_and_hiding_a_history_folder_is_drafted() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        view_model.set_known_folders([SITE, SHOP])
        assert view_model.has_history_rows

        view_model.toggle_folder_pin(SHOP)
        view_model.toggle_folder_shown(SITE)
        assert [(row.is_pinned, row.is_shown) for row in view_model.history_rows] == [(True, True), (False, False)]
        view_model.toggle_folder_pin(SHOP)
        view_model.toggle_folder_pin(SHOP)
        view_model.toggle_folder_shown(SITE)
        view_model.toggle_folder_shown(SITE)
        view_model.apply_draft()

        assert opened.actions.applied == [SettingsDraft(history=HistoryFolders(pinned=(SHOP,), hidden=(SITE,)))]

    run(scenario)
