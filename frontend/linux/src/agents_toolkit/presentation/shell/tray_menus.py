"""The tray icon's menu: new agent (one entry per installed agent when there are several), new agent in a folder, add
subscription, settings, language, data folder, exit. Also the card's menus: the folder arrow, "+", the view button, a
tile's and a history tab's (UI/Common/Shell/TrayMenus.cs, FolderMenuActions.cs).

A menu is a tuple of presentation.menu entries; a command that starts asynchronous work spawns it when chosen.
"""

from __future__ import annotations

import logging
from collections.abc import Callable, Coroutine, Sequence
from dataclasses import dataclass
from functools import partial
from typing import Any

from agents_toolkit.domain import agents as agent_kinds
from agents_toolkit.domain import draft, launch, tile_looks
from agents_toolkit.domain import launch_methods as methods_rules
from agents_toolkit.domain.config import ALL_LANGUAGES
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu
from agents_toolkit.presentation.menus.folder_menu import FolderMenu, FolderMenuRow
from agents_toolkit.presentation.settings import methods_page
from agents_toolkit.presentation.shell.agent_actions import AgentActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.presentation.texts import Texts, state_texts, texts_for
from agents_toolkit.protocol.backend import BackendState
from agents_toolkit.protocol.models import (
    AgentKind,
    AgentLaunchConfigs,
    AppConfig,
    LaunchAppsSnapshot,
    LaunchHelperState,
    LaunchMethods,
    TileColor,
    TileLook,
    TileMode,
)

_log = logging.getLogger(__name__)

_VIEWS = (TileMode.ROW, TileMode.TWO_ROWS, TileMode.LIST)


@dataclass(frozen=True, slots=True)
class FolderMenuActions:
    """What the folder menu does: start an agent in a folder or in a chosen one; pin a folder (None = last used) or a
    chosen one.

    configurations: the selected tile's "Configuration" entries (`tile_config`); None = no submenu.
    launch_methods: the selected tile's "Launch in" entries (`tile_launch`); None = no submenu.
    """

    start_in: Callable[[str], None]
    choose: Callable[[], None]
    pin: Callable[[str | None], None]
    choose_pin: Callable[[], None]
    configurations: tuple[MenuEntry, ...] | None = None
    launch_methods: tuple[MenuEntry, ...] | None = None


def build(
    state: BackendState,
    recent_folders: Sequence[str],
    agents: Sequence[AgentKind],
    actions: AgentActions,
    open_add_subscription: Callable[[AgentKind], None],
    show_settings: Callable[[], None],
    exit: Callable[[], None],
    open_card: Callable[[], None] | None = None,
) -> tuple[MenuEntry, ...]:
    """The tray icon's menu. agents: the installed ones. open_add_subscription: "Add subscription ▸" an agent, the Add
    subscription window for it. open_card: the "Open card" entry at the top, for a tray whose click opens this menu
    (GNOME); None = none."""
    texts = state_texts(state)
    folder_menu = folders(
        state.config,
        recent_folders,
        texts,
        FolderMenuActions(
            actions.new_agent,
            _later(actions.choose_folder, "tray menu: choose a folder"),
            actions.pin_folder,
            _later(actions.choose_pinned_folder, "tray menu: choose the default folder"),
        ),
    )

    top: tuple[MenuEntry, ...] = (
        () if open_card is None else (MenuCommand(texts.open_card, open_card, is_default=True), MenuSeparator())
    )
    return (
        *top,
        _new_agent(state, agents, actions),
        SubMenu(texts.new_agent_in, folder_menu),
        MenuSeparator(),
        SubMenu(texts.add_subscription, add_subscription(open_add_subscription)),
        MenuCommand(texts.settings_menu, show_settings),
        SubMenu(
            texts.language_menu,
            tuple(
                MenuCommand(
                    texts_for(language).language_name,
                    partial(actions.set_language, language),
                    is_checked=texts.language == language,
                )
                for language in ALL_LANGUAGES
            ),
        ),
        MenuCommand(texts.open_data_folder, actions.open_data_folder),
        MenuSeparator(),
        MenuCommand(texts.exit, exit),
    )


def folders(
    config: AppConfig, recent_folders: Sequence[str], texts: Texts, actions: FolderMenuActions
) -> tuple[MenuEntry, ...]:
    """ "New agent in…" in the tray icon's menu: the default folder (in bold), the last and the other recent folders
    (the hidden ones left out), "Choose folder…", and "Default folder" to pin one. It starts the default agent there."""
    return (
        *(
            MenuCommand(folder, partial(actions.start_in, folder), is_default=index == 0)
            for index, folder in enumerate(draft.start_in(config, recent_folders))
        ),
        MenuSeparator(),
        *_folders_rest(config, recent_folders, texts, actions),
    )


def folder_menu(
    config: AppConfig,
    recent_folders: Sequence[str],
    texts: Texts,
    actions: FolderMenuActions,
    hide: Callable[[str], None],
) -> FolderMenu:
    """The card's "New agent in" (the arrow next to "New agent"): the same folders with a search box over them and a
    hide button on each but the default one, then the rest; it starts the selected tile's agent."""
    rows = tuple(
        FolderMenuRow(
            folder,
            index == 0,
            partial(actions.start_in, folder),
            None if index == 0 else partial(hide, folder),
        )
        for index, folder in enumerate(draft.start_in(config, recent_folders))
    )
    return FolderMenu(
        rows,
        _folders_rest(config, recent_folders, texts, actions),
        texts.search_folders,
        texts.hide_folder,
        texts.no_folder_matches,
    )


def _folders_rest(
    config: AppConfig, recent_folders: Sequence[str], texts: Texts, actions: FolderMenuActions
) -> tuple[MenuEntry, ...]:
    """ "New agent in" after its folders: Choose folder…, the default folder, a tile's configuration and method."""
    configurations = actions.configurations
    methods = actions.launch_methods
    return (
        MenuCommand(texts.choose_folder, actions.choose, id="choose-folder"),
        MenuSeparator(),
        SubMenu(texts.default_folder_menu, _default_folder(config, recent_folders, texts, actions)),
        *((MenuSeparator(), SubMenu(texts.configuration_menu, configurations)) if configurations is not None else ()),
        *((SubMenu(texts.launch_method_menu, methods),) if methods is not None else ()),
    )


def tile_config(
    texts: Texts,
    configs: AgentLaunchConfigs,
    account_id: str,
    choose: Callable[[str | None], None],
    edit: Callable[[], None],
) -> tuple[MenuEntry, ...]:
    """A tile's "Configuration": the agent's default (named), none, or one of the agent's configurations, the tile's own
    choice checked; then "Edit configurations…". `choose` gets None (follow the default), launch.NONE_CHOICE or a
    configuration's id."""
    choice = launch.choice_of(configs, account_id)
    default = launch.default_of(configs)
    return (
        MenuCommand(
            texts.agent_default(default.name if default is not None else None),
            partial(choose, None),
            is_checked=choice is None,
        ),
        MenuCommand(
            texts.no_configuration, partial(choose, launch.NONE_CHOICE), is_checked=choice == launch.NONE_CHOICE
        ),
        *((MenuSeparator(),) if configs.items else ()),
        *(MenuCommand(item.name, partial(choose, item.id), is_checked=choice == item.id) for item in configs.items),
        MenuSeparator(),
        MenuCommand(texts.edit_configurations, edit),
    )


def tile_launch(
    texts: Texts,
    apps: LaunchAppsSnapshot,
    methods: LaunchMethods,
    agent: AgentKind,
    account_id: str,
    choose: Callable[[str | None], None],
    edit: Callable[[], None],
) -> tuple[MenuEntry, ...]:
    """A tile's "Launch in": the default method (named), then every app found, the tile's own choice checked; then
    "Edit launch methods…". `choose` gets None (follow the default) or an app's code; an IDE that lacks the plugin says
    so and opens the Method page instead (`edit`), where the plugin is installed."""
    choice = methods_rules.choice_of(methods, agent, account_id)
    default_name = texts.app_name_in(apps, methods_rules.resolve(apps, methods.default_id))
    return (
        MenuCommand(texts.method_default(default_name), partial(choose, None), is_checked=choice is None),
        MenuSeparator(),
        *(
            MenuCommand(
                methods_page.option_text(app, texts),
                edit
                if methods_rules.is_ide(app) and app.helper == LaunchHelperState.MISSING
                else partial(choose, app.id),
                is_checked=choice == app.id,
            )
            for app in apps.apps
        ),
        MenuSeparator(),
        MenuCommand(texts.edit_launch_methods, edit),
    )


def add_subscription(add: Callable[[AgentKind], None]) -> tuple[MenuEntry, ...]:
    """The card's "+" and the tray menu's "Add subscription": which agent the subscription is for, every agent whether
    installed or not. Each opens the Add subscription window for it, which asks for the machine and installs the agent
    where it is missing."""
    return tuple(
        MenuCommand(agent_kinds.display_name(agent) + "…", partial(add, agent), id=agent_kinds.code(agent))
        for agent in agent_kinds.ALL
    )


def subscription_views(
    texts: Texts,
    current: TileMode,
    choose: Callable[[TileMode], None],
    hidden: int,
    show_all: Callable[[], None],
    tile_settings: Callable[[], None],
) -> tuple[MenuEntry, ...]:
    """The view button under "+": tiles, icons or a list (the current one checked), then "Show hidden tiles (n)" while
    some are hidden, and the tiles page of the settings."""
    return (
        *(MenuCommand(texts.view_name(view), partial(choose, view), is_checked=view == current) for view in _VIEWS),
        MenuSeparator(),
        *((MenuCommand(texts.show_hidden_tiles_count(hidden), show_all),) if hidden > 0 else ()),
        MenuCommand(texts.tile_settings_menu, tile_settings),
    )


def history_tab(
    texts: Texts,
    pinned: bool,
    toggle_pin: Callable[[], None],
    hide: Callable[[], None],
    history_settings: Callable[[], None],
) -> tuple[MenuEntry, ...]:
    """A right click on a folder's tab in the history: pin or unpin it, hide the folder, the history page of the
    settings."""
    return (
        MenuCommand(texts.unpin_tab if pinned else texts.pin_tab, toggle_pin),
        MenuCommand(texts.hide_folder, hide),
        MenuSeparator(),
        MenuCommand(texts.history_settings_menu, history_settings),
    )


def tile(
    texts: Texts,
    look: TileLook,
    hide: Callable[[], None],
    background: Callable[[TileColor], None],
    tile_settings: Callable[[], None],
    configurations: Sequence[MenuEntry],
    launch_methods: Sequence[MenuEntry] | None = None,
    open_browser: Callable[[], None] | None = None,
) -> tuple[MenuEntry, ...]:
    """A right click on a tile: its "Configuration" entries (`tile_config`), its "Launch in" entries (`tile_launch`;
    None while the apps are not known), "Open browser" (`open_browser`: opens the subscription's browser profile; None
    when it has none), hide it, its background (the current one checked), the tiles page of the settings."""
    return (
        SubMenu(texts.configuration_menu, tuple(configurations)),
        *((SubMenu(texts.launch_method_menu, tuple(launch_methods)),) if launch_methods is not None else ()),
        *((MenuCommand(texts.open_browser, open_browser),) if open_browser is not None else ()),
        MenuSeparator(),
        MenuCommand(texts.hide_tile, hide),
        SubMenu(
            texts.tile_background_menu,
            tuple(
                MenuCommand(texts.tile_color_name(color), partial(background, color), is_checked=look.color == color)
                for color in tile_looks.ALL_COLORS
            ),
        ),
        MenuSeparator(),
        MenuCommand(texts.tile_settings_menu, tile_settings),
    )


def _default_folder(
    config: AppConfig, recent_folders: Sequence[str], texts: Texts, actions: FolderMenuActions
) -> tuple[MenuEntry, ...]:
    """ "Default folder": "Last used" (checked while nothing is pinned), the folders to pin (the pinned one checked),
    "Choose folder…" to pin another."""
    pinned = config.pinned_folder
    to_pin = draft.to_pin(config, recent_folders)
    return (
        MenuCommand(texts.last_used_folder, partial(actions.pin, None), is_checked=pinned is None),
        MenuSeparator(),
        *(
            MenuCommand(folder, partial(actions.pin, folder), is_checked=draft.same_folder(folder, pinned))
            for folder in to_pin
        ),
        *((MenuSeparator(),) if to_pin else ()),
        MenuCommand(texts.choose_folder, actions.choose_pin),
    )


def _new_agent(state: BackendState, agents: Sequence[AgentKind], actions: AgentActions) -> MenuEntry:
    """The installed agents: one is a plain command that starts it, several a submenu with the default one in bold;
    none, a disabled command (the card shows the way to Installations)."""
    texts = state_texts(state)
    if len(agents) <= 1:
        if not agents:
            return MenuCommand(texts.new_agent, _nothing, is_enabled=False)
        return MenuCommand(texts.new_agent, partial(actions.new_agent_with, None, agents[0]), is_default=True)

    default_agent = agent_kinds.launch_default(state.config.default_agent, agents)
    return SubMenu(
        texts.new_agent,
        tuple(
            MenuCommand(
                agent_kinds.display_name(agent),
                partial(actions.new_agent_with, None, agent),
                is_default=agent == default_agent,
            )
            for agent in agents
        ),
    )


def _later(work: Callable[[], Coroutine[Any, Any, None]], what: str) -> Callable[[], None]:
    """A command that starts `work` when chosen (C#'s `() => _ = actions.ChooseFolderAsync()`)."""

    def run() -> None:
        spawn(work(), _log, what)

    return run


def _nothing() -> None:
    """The disabled "New agent"'s command."""
