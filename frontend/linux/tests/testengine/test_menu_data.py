from __future__ import annotations

import pytest

from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu
from agents_toolkit.testengine import menu_data
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode

RAN: list[str] = []

MENU: tuple[MenuEntry, ...] = (
    MenuCommand("Settings…", lambda: RAN.append("settings"), is_default=True),
    MenuSeparator(),
    SubMenu(
        "Language",
        (
            MenuCommand("English", lambda: RAN.append("en"), is_checked=True),
            MenuCommand("Русский", lambda: RAN.append("ru")),
        ),
    ),
    MenuCommand("New agent", lambda: RAN.append("new"), is_enabled=False),
)


def test_a_menu_becomes_data_with_its_states() -> None:
    data = menu_data.of(MENU)

    assert [item["type"] for item in data] == ["command", "separator", "submenu", "command"]
    assert data[0] == {"type": "command", "text": "Settings…", "checked": False, "enabled": True, "default": True}
    language = data[2]["items"]
    assert isinstance(language, list)
    assert language[0]["checked"] is True
    assert data[3]["enabled"] is False


def test_an_entry_is_found_by_its_texts_submenus_first() -> None:
    menu_data.find(MENU, ["Language", "Русский"]).run()

    assert "ru" in RAN
    assert menu_data.find(MENU, ["Settings…"]).text == "Settings…"


@pytest.mark.parametrize(
    ("path", "code"),
    [
        (["Exit"], RpcErrorCode.NOT_FOUND),
        (["New agent"], RpcErrorCode.NOT_ACTIONABLE),
        (["Language"], RpcErrorCode.NOT_ACTIONABLE),
        (["Settings…", "More"], RpcErrorCode.NOT_ACTIONABLE),
        ([], RpcErrorCode.INVALID_PARAMS),
    ],
)
def test_a_missing_greyed_or_misread_entry_is_refused(path: list[str], code: RpcErrorCode) -> None:
    with pytest.raises(EngineError) as error:
        menu_data.find(MENU, path)

    assert error.value.code == code
