"""The tray icon's menu and the card's menus (UI/Common/Shell/TrayMenus.cs, FolderMenuActions.cs). The MAUI client has
no tests of TrayMenus; these cover the menus' shapes and what their commands do."""

from __future__ import annotations

import asyncio
import dataclasses
from collections.abc import Sequence
from types import MappingProxyType

from agents_toolkit.domain import launch
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu
from agents_toolkit.presentation.shell import tray_menus
from agents_toolkit.presentation.shell.tray_menus import FolderMenuActions
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol import api
from agents_toolkit.protocol.models import (
    AgentKind,
    AgentLaunchConfigs,
    Language,
    LaunchConfig,
    LaunchRequest,
    TileColor,
    TileLook,
    TileMode,
)
from presentation.shell.fakes import HOME, Shell, make_config, make_shell, settle

T = texts_for(Language.EN)
RU = texts_for(Language.RU)
PLAN = LaunchConfig(id="plan", name="Plan", arguments=(), environment=())
REVIEW = LaunchConfig(id="review", name="Review", arguments=(), environment=())


def _noop() -> None:
    pass


def _command(
    text: str, *, default: bool = False, checked: bool = False, enabled: bool = True, id: str | None = None
) -> MenuCommand:
    """An expected command: commands compare without their `run`."""
    return MenuCommand(text, _noop, is_default=default, is_checked=checked, is_enabled=enabled, id=id)


def _noop_agent(_: AgentKind) -> None:
    pass


def _noop_color(_: TileColor) -> None:
    pass


def _add_entries() -> tuple[MenuEntry, ...]:
    """The expected "Add subscription ▸" entries: every agent, installed or not."""
    return (
        _command("Claude…", id="claude"),
        _command("Codex…", id="codex"),
        _command("Antigravity…", id="antigravity"),
    )


def _menu(shell: Shell, agents: Sequence[AgentKind], folders: Sequence[str] = ()) -> tuple[MenuEntry, ...]:
    return tray_menus.build(shell.backend.state, folders, agents, shell.actions, _noop_agent, _noop, _noop)


def _entry(entries: Sequence[MenuEntry], text: str) -> MenuEntry:
    return next(entry for entry in entries if not isinstance(entry, MenuSeparator) and entry.text == text)


def _choose(entries: Sequence[MenuEntry], *path: str) -> None:
    """Runs the command at `path` (submenu texts, then the command's)."""
    entry = _entry(entries, path[0])
    if isinstance(entry, SubMenu):
        _choose(entry.items, *path[1:])
        return
    assert isinstance(entry, MenuCommand)
    entry.run()


def _folder_menu_of_home() -> SubMenu:
    return SubMenu(
        T.new_agent_in,
        (
            _command(HOME, default=True),
            MenuSeparator(),
            _command(T.choose_folder, id="choose-folder"),
            MenuSeparator(),
            SubMenu(
                T.default_folder_menu,
                (_command(T.last_used_folder, checked=True), MenuSeparator(), _command(T.choose_folder)),
            ),
        ),
    )


# build


def test_the_tray_menu_with_one_agent_starts_it_from_a_bold_command() -> None:
    menu = _menu(make_shell(), (AgentKind.CLAUDE,))

    assert menu == (
        _command(T.new_agent, default=True),
        _folder_menu_of_home(),
        MenuSeparator(),
        SubMenu(T.add_subscription, _add_entries()),
        _command(T.settings_menu),
        SubMenu(T.language_menu, (_command(T.language_name, checked=True), _command(RU.language_name))),
        _command(T.open_data_folder),
        MenuSeparator(),
        _command(T.exit),
    )


def test_the_tray_menu_with_several_agents_offers_each_with_the_default_in_bold() -> None:
    shell = make_shell(make_config(default_agent=AgentKind.CODEX))

    assert _menu(shell, (AgentKind.CLAUDE, AgentKind.CODEX))[0] == SubMenu(
        T.new_agent, (_command("Claude"), _command("Codex", default=True))
    )
    assert _menu(shell, (AgentKind.ANTIGRAVITY, AgentKind.CLAUDE))[0] == SubMenu(
        T.new_agent, (_command("Antigravity", default=True), _command("Claude"))
    )


def test_the_tray_menu_without_agents_has_a_disabled_new_agent() -> None:
    assert _menu(make_shell(), ())[0] == _command(T.new_agent, enabled=False)


def test_a_tray_that_opens_its_menu_on_click_gets_open_card_first() -> None:
    shell = make_shell()
    opened: list[bool] = []
    menu = tray_menus.build(
        shell.backend.state,
        (),
        (AgentKind.CLAUDE,),
        shell.actions,
        _noop_agent,
        _noop,
        _noop,
        lambda: opened.append(True),
    )

    assert menu[:3] == (_command(T.open_card, default=True), MenuSeparator(), _command(T.new_agent, default=True))
    _choose(menu, T.open_card)
    assert opened == [True]


def test_the_language_menu_checks_the_language_in_use_and_names_each_in_itself() -> None:
    menu = _menu(make_shell(make_config(language=Language.RU)), (AgentKind.CLAUDE,))

    assert _entry(menu, RU.language_menu) == SubMenu(
        RU.language_menu, (_command(T.language_name), _command(RU.language_name, checked=True))
    )
    assert menu[-1] == _command(RU.exit)


def test_the_tray_menu_commands_reach_the_actions_and_the_callbacks() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shown: list[str] = []
        menu = tray_menus.build(
            shell.backend.state,
            (HOME + "/site",),
            (AgentKind.CODEX,),
            shell.actions,
            lambda agent: shown.append("add " + agent.value),
            lambda: shown.append("settings"),
            lambda: shown.append("exit"),
        )
        shell.platform.pick_answer = HOME + "/picked"
        _choose(menu, T.new_agent)
        _choose(menu, T.new_agent_in, HOME + "/site")
        _choose(menu, T.new_agent_in, T.choose_folder)
        await settle()
        _choose(menu, T.new_agent_in, T.default_folder_menu, HOME + "/site")
        _choose(menu, T.new_agent_in, T.default_folder_menu, T.last_used_folder)
        _choose(menu, T.new_agent_in, T.default_folder_menu, T.choose_folder)
        await settle()
        _choose(menu, T.language_menu, RU.language_name)
        _choose(menu, T.open_data_folder)
        await settle()
        _choose(menu, T.add_subscription, "Codex…")
        for text in (T.settings_menu, T.exit):
            _choose(menu, text)

        assert shell.backend.launched() == [
            LaunchRequest(folder=HOME, account_id="codex", agent=AgentKind.CODEX, sign_in=False),
            LaunchRequest(folder=HOME + "/site", account_id="main", agent=AgentKind.CLAUDE, sign_in=False),
            LaunchRequest(folder=HOME + "/picked", account_id="main", agent=AgentKind.CLAUDE, sign_in=False),
        ]
        assert shell.backend.params_of(api.SETTINGS_PIN_FOLDER) == [
            {"folder": HOME + "/site"},
            {},
            {"folder": HOME + "/picked"},
        ]
        assert shell.backend.params_of(api.SETTINGS_SET_LANGUAGE) == [{"language": "ru"}]
        assert api.LAUNCH_OPEN_DATA_FOLDER in shell.backend.methods()
        assert shown == ["add codex", "settings", "exit"]

    asyncio.run(scenario())


# folders


def test_the_folder_menu_lists_the_default_folder_first_then_the_others_once() -> None:
    config = make_config(pinned_folder=HOME + "/pinned", last_folder=HOME + "/last")
    started: list[str] = []
    pinned: list[str | None] = []
    configurations = (_command("Plan"),)
    actions = FolderMenuActions(started.append, _noop, pinned.append, _noop, configurations)
    menu = tray_menus.folders(config, (HOME + "/a", HOME + "/LAST", HOME + "/pinned"), T, actions)

    assert menu == (
        _command(HOME + "/pinned", default=True),
        _command(HOME + "/last"),
        _command(HOME + "/a"),
        MenuSeparator(),
        _command(T.choose_folder, id="choose-folder"),
        MenuSeparator(),
        SubMenu(
            T.default_folder_menu,
            (
                _command(T.last_used_folder),
                MenuSeparator(),
                _command(HOME + "/pinned", checked=True),
                _command(HOME + "/last"),
                _command(HOME + "/a"),
                MenuSeparator(),
                _command(T.choose_folder),
            ),
        ),
        MenuSeparator(),
        SubMenu(T.configuration_menu, configurations),
    )
    _choose(menu, HOME + "/a")
    _choose(menu, T.default_folder_menu, T.last_used_folder)
    _choose(menu, T.default_folder_menu, HOME + "/last")
    assert started == [HOME + "/a"]
    assert pinned == [None, HOME + "/last"]


def test_the_pinned_folder_is_checked_case_aside() -> None:
    config = make_config(pinned_folder=HOME + "/Site")
    menu = tray_menus.folders(config, (HOME + "/site",), T, FolderMenuActions(_noop_str, _noop, _noop_pin, _noop))
    default_folder = _entry(menu, T.default_folder_menu)

    assert isinstance(default_folder, SubMenu)
    assert default_folder.items[2] == _command(HOME + "/Site", checked=True)
    assert len(default_folder.items) == 5


def _noop_str(_: str) -> None:
    pass


def _noop_pin(_: str | None) -> None:
    pass


# tile_config


def test_a_tile_configuration_menu_checks_the_tile_own_choice() -> None:
    configs = AgentLaunchConfigs(
        items=(PLAN, REVIEW), default_id="plan", subscriptions=MappingProxyType({"work": "review"})
    )
    chosen: list[str | None] = []
    edited: list[bool] = []
    menu = tray_menus.tile_config(T, configs, "work", chosen.append, lambda: edited.append(True))

    assert menu == (
        _command(T.agent_default("Plan")),
        _command(T.no_configuration),
        MenuSeparator(),
        _command("Plan"),
        _command("Review", checked=True),
        MenuSeparator(),
        _command(T.edit_configurations),
    )
    for text in (T.agent_default("Plan"), T.no_configuration, "Plan", T.edit_configurations):
        _choose(menu, text)
    assert chosen == [None, launch.NONE_CHOICE, "plan"]
    assert edited == [True]


def test_a_tile_without_configurations_follows_the_default_or_none() -> None:
    following = tray_menus.tile_config(T, launch.AGENT_CONFIGS_NONE, "work", _noop_pin, _noop)
    none = launch.with_subscription(launch.AGENT_CONFIGS_NONE, "work", launch.NONE_CHOICE)

    assert following == (
        _command(T.agent_default(None), checked=True),
        _command(T.no_configuration),
        MenuSeparator(),
        _command(T.edit_configurations),
    )
    assert tray_menus.tile_config(T, none, "work", _noop_pin, _noop)[1] == _command(T.no_configuration, checked=True)


# The card's other menus


def test_add_subscription_offers_every_agent_each_opening_the_window_for_it() -> None:
    opened: list[AgentKind] = []
    menu = tray_menus.add_subscription(opened.append)

    assert menu == _add_entries()
    for text in ("Claude…", "Codex…", "Antigravity…"):
        _choose(menu, text)
    assert opened == [AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY]


def test_the_view_menu_checks_the_current_view_and_shows_hidden_tiles_only_when_some_are() -> None:
    chosen: list[TileMode] = []
    menu = tray_menus.subscription_views(T, TileMode.TWO_ROWS, chosen.append, 2, _noop, _noop)

    assert menu == (
        _command(T.view_tiles),
        _command(T.view_icons, checked=True),
        _command(T.view_list),
        MenuSeparator(),
        _command(T.show_hidden_tiles_count(2)),
        _command(T.tile_settings_menu),
    )
    _choose(menu, T.view_list)
    assert chosen == [TileMode.LIST]
    assert tray_menus.subscription_views(T, TileMode.ROW, chosen.append, 0, _noop, _noop)[3:] == (
        MenuSeparator(),
        _command(T.tile_settings_menu),
    )


def test_a_history_tab_menu_pins_or_unpins() -> None:
    assert tray_menus.history_tab(T, False, _noop, _noop, _noop) == (
        _command(T.pin_tab),
        _command(T.hide_folder),
        MenuSeparator(),
        _command(T.history_settings_menu),
    )
    assert tray_menus.history_tab(T, True, _noop, _noop, _noop)[0] == _command(T.unpin_tab)


def test_a_tile_menu_checks_its_background() -> None:
    picked: list[TileColor] = []
    configurations = (_command(T.no_configuration),)
    menu = tray_menus.tile(T, TileLook(hidden=False, color=TileColor.BLUE), _noop, picked.append, _noop, configurations)

    assert menu == (
        SubMenu(T.configuration_menu, configurations),
        MenuSeparator(),
        _command(T.hide_tile),
        SubMenu(
            T.tile_background_menu,
            tuple(_command(T.tile_color_name(color), checked=color == TileColor.BLUE) for color in TileColor),
        ),
        MenuSeparator(),
        _command(T.tile_settings_menu),
    )
    _choose(menu, T.tile_background_menu, T.tile_color_name(TileColor.GREEN))
    assert picked == [TileColor.GREEN]


def test_a_tile_with_a_browser_profile_offers_to_open_it_and_one_without_does_not() -> None:
    opened: list[str] = []
    look = TileLook(hidden=False, color=TileColor.BLUE)

    with_profile = tray_menus.tile(T, look, _noop, _noop_color, _noop, (), None, lambda: opened.append("chrome"))
    without = tray_menus.tile(T, look, _noop, _noop_color, _noop, (), None)
    command = next(entry for entry in with_profile if isinstance(entry, MenuCommand) and entry.text == T.open_browser)
    command.run()

    assert opened == ["chrome"]
    assert not any(isinstance(entry, MenuCommand) and entry.text == T.open_browser for entry in without)
    # After the launch methods, before the hide separator.
    names = [entry.text for entry in with_profile if isinstance(entry, MenuCommand | SubMenu)]
    assert names.index(T.open_browser) < names.index(T.hide_tile)


def test_the_card_s_folder_menu_hides_every_folder_but_the_default_one() -> None:
    config = dataclasses.replace(
        make_config(pinned_folder=HOME + "/pinned", last_folder=HOME + "/last"), hidden_folders=(HOME + "/old",)
    )
    started: list[str] = []
    hidden: list[str] = []
    actions = FolderMenuActions(started.append, _noop, _noop_pin, _noop)
    menu = tray_menus.folder_menu(config, (HOME + "/a", HOME + "/old"), T, actions, hidden.append)

    assert [(row.folder, row.is_default, row.hide is not None) for row in menu.folders] == [
        (HOME + "/pinned", True, False),
        (HOME + "/last", False, True),
        (HOME + "/a", False, True),
    ]
    assert menu.rest[0] == _command(T.choose_folder, id="choose-folder")
    assert (menu.search_placeholder, menu.hide_tip, menu.no_match) == (
        T.search_folders,
        T.hide_folder,
        T.no_folder_matches,
    )
    menu.folders[2].start()
    hide = menu.folders[1].hide
    assert hide is not None
    hide()
    assert (started, hidden) == ([HOME + "/a"], [HOME + "/last"])
