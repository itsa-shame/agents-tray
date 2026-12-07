"""The app's own menus as data: rows, levels and the choice (UI/Components/Menus/MenuRows.cs, MenuLayer.cs: no C#
tests, their logic without the MAUI views)."""

from __future__ import annotations

import asyncio
import math

from agents_tray.design import icons
from agents_tray.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu
from agents_tray.presentation.menus import menu_rows
from agents_tray.presentation.menus.menu_rows import MenuRowKind
from agents_tray.presentation.menus.menu_state import CHROME, EDGE, MenuState
from agents_tray.presentation.menus.models import MenuFrame


def nothing() -> None:
    pass


TILES = MenuCommand("Tiles", nothing, is_checked=True, id="tiles")
LIST = MenuCommand("List", nothing, id="list")
GONE = MenuCommand("Gone", nothing, is_enabled=False)
COLORS = SubMenu("Background", (MenuCommand("Red", nothing, id="red"), MenuCommand("Blue", nothing)))
MENU: tuple[MenuEntry, ...] = (TILES, LIST, MenuSeparator(), GONE, COLORS)


def test_rows_line_up_their_marks_chevrons_and_texts() -> None:
    built = menu_rows.build(None, MENU)

    assert [row.kind for row in built.rows] == [
        MenuRowKind.COMMAND,
        MenuRowKind.COMMAND,
        MenuRowKind.SEPARATOR,
        MenuRowKind.COMMAND,
        MenuRowKind.SUBMENU,
    ]
    assert (built.columns.marks, built.columns.chevrons) == (True, True)
    assert [row.mark for row in built.rows] == [icons.CHECK, None, None, None, None]
    assert built.rows[4].chevron == icons.CHEVRON_RIGHT
    assert [row.automation_id for row in built.rows] == ["menu-item:tiles", "menu-item:list", None, None, None]
    assert [row.tappable for row in built.rows] == [True, True, False, False, True]
    assert built.rows[3].enabled is False
    assert built.height == 4 * menu_rows.ROW_HEIGHT + menu_rows.SEPARATOR_HEIGHT
    assert built.fixed_width == 2 * menu_rows.ROW_PADDING + 2 * (menu_rows.MARK_COLUMN + menu_rows.COLUMN_GAP)


def test_a_submenu_has_a_way_back_and_a_plain_menu_no_columns() -> None:
    submenu = menu_rows.build("Background", COLORS.items)
    plain = menu_rows.build(None, (LIST, MenuCommand("Default", nothing, is_default=True)))

    assert [row.kind for row in submenu.rows[:2]] == [MenuRowKind.BACK, MenuRowKind.SEPARATOR]
    assert (submenu.rows[0].text, submenu.rows[0].strong, submenu.rows[0].mark) == (
        "Background",
        True,
        icons.CHEVRON_LEFT,
    )
    assert (submenu.columns.marks, submenu.columns.chevrons) == (True, False)
    assert (plain.columns.marks, plain.columns.chevrons) == (False, False)
    assert plain.rows[1].strong
    assert plain.fixed_width == 2 * menu_rows.ROW_PADDING


def test_the_width_takes_the_widest_measured_text_or_an_estimate() -> None:
    built = menu_rows.build(None, (MenuCommand("A rather long entry of the menu", nothing),))

    assert menu_rows.width(built, lambda text, strong: 200.4) == 201 + built.fixed_width
    assert (
        menu_rows.width(built) == math.ceil(len(built.rows[0].text) * menu_rows.FALLBACK_CHAR_WIDTH) + built.fixed_width
    )
    assert menu_rows.width(menu_rows.build(None, (LIST,))) == menu_rows.MIN_LIST_WIDTH


def test_a_menu_opens_at_the_pointer_and_completes_with_the_chosen_command() -> None:
    async def run() -> None:
        state = MenuState()
        names: list[str] = []
        state.watch_all(names.append)
        state.remember_pointer(100, 60)

        chosen = state.show(MENU, 380, 500)
        state.remember_pointer(5, 5)

        assert state.is_open
        assert state.depth == 1
        built = state.built
        assert built is not None
        width = menu_rows.width(built, lambda text, strong: 50)
        assert state.frame(lambda text, strong: 50) == MenuFrame(
            100, 60, width + CHROME, built.height + CHROME, built.height
        )

        state.activate(built.rows[1])

        assert await chosen is LIST
        assert not state.is_open
        assert state.built is None
        assert state.frame() is None
        assert names == ["built", "is_open", "is_open", "built"]

    asyncio.run(run())


def test_a_submenu_replaces_the_list_and_esc_goes_back_then_closes() -> None:
    async def run() -> None:
        state = MenuState()
        chosen = state.show(MENU, 380, 500)
        built = state.built
        assert built is not None

        state.activate(built.rows[3])
        state.activate(built.rows[4])
        submenu = state.built
        assert submenu is not None

        assert state.depth == 2
        assert [row.text for row in submenu.rows] == ["Background", "", "Red", "Blue"]

        state.activate(submenu.rows[0])

        assert state.depth == 1
        assert state.back()
        assert not state.back()
        assert await chosen is None

    asyncio.run(run())


def test_a_new_menu_or_a_dismissal_closes_the_open_one_without_a_choice() -> None:
    async def run() -> None:
        state = MenuState()
        first = state.show(MENU, 380, 500)
        second = state.show((COLORS,), 380, 500)
        built = state.built
        assert built is not None

        state.dismiss()
        state.activate(built.rows[0])

        assert await first is None
        assert await second is None
        assert state.frame() is None

    asyncio.run(run())


def test_without_an_area_or_a_pointer_seen_the_menu_falls_back() -> None:
    async def run() -> None:
        state = MenuState()

        assert await state.show(MENU, 0, 500) is None
        assert not state.is_open

        state.show(MENU, 380, 500)
        frame = state.frame()

        assert frame is not None
        assert (frame.left, frame.top) == (EDGE, EDGE)
        state.dismiss()

    asyncio.run(run())
