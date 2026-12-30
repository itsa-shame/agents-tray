"""The settings draft and the folder choices (Domain.Tests/Config/Draft/SettingsDraftTests.cs,
FolderChoicesTests.cs)."""

from __future__ import annotations

import dataclasses

from agents_toolkit.domain import config, draft, hidden_folders, history, hotkeys, launch, launch_presets, tile_looks
from agents_toolkit.protocol.models import (
    AgentKind,
    DefaultChoice,
    FolderPin,
    HotkeyAction,
    Language,
    SettingsDraft,
    TerminalTarget,
    TileColor,
    TileLook,
    TileMode,
    ViewChoice,
)

HOME = "/home/user"
SITE = "/home/user/projects/site"
SHOP = "/home/user/projects/shop"
IMPORTER = "/home/user/projects/importer"

SAVED = dataclasses.replace(config.defaults(HOME), pinned_folder=SITE, launch_configs=launch.LAUNCH_CONFIGS_NONE)
KEYS = hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.TOGGLE_CARD, hotkeys.parse("Win+Alt+A"))
DEFAULTS = config.defaults(HOME)

HIDDEN = TileLook(hidden=True, color=TileColor.NONE)
GREEN = TileLook(hidden=False, color=TileColor.GREEN)
RED = TileLook(hidden=False, color=TileColor.RED)


def looks(*entries: tuple[str, TileLook]) -> dict[str, TileLook]:
    result = dict(tile_looks.NONE)
    for key, look in entries:
        result = dict(tile_looks.with_look(result, key, look))
    return result


# SettingsDraftTests


def test_a_fresh_draft_changes_nothing() -> None:
    assert draft.is_empty(draft.NONE)
    assert draft.apply_to(draft.NONE, SAVED) == SAVED


def test_the_terminal_emulator_is_drafted_as_typed_and_empty_means_automatic() -> None:
    saved = dataclasses.replace(SAVED, terminal_app="foot")

    assert draft.apply_to(SettingsDraft(terminal_app=draft.terminal_app_choice("  kitty ")), saved).terminal_app == (
        "kitty"
    )
    assert draft.apply_to(SettingsDraft(terminal_app=draft.terminal_app_choice("   ")), saved).terminal_app is None
    assert draft.is_empty(draft.against(SettingsDraft(terminal_app=draft.terminal_app_choice("foot")), saved, "main"))
    app = draft.terminal_app_choice("x" * 300).app
    assert app is not None
    assert len(app) == draft.TERMINAL_APP_MAX_LENGTH


def test_a_change_back_to_the_saved_value_is_no_change() -> None:
    changed = SettingsDraft(
        language=Language.EN,
        default=DefaultChoice(id="main", agent=AgentKind.CLAUDE),
        folder=FolderPin(folder=SITE),
        terminal=TerminalTarget.NEW_WINDOW,
        hotkeys=hotkeys.NONE,
    )

    assert draft.is_empty(draft.against(changed, SAVED, "main"))


def test_real_changes_stay() -> None:
    changed = SettingsDraft(
        language=Language.RU,
        default=DefaultChoice(id="codex", agent=AgentKind.CODEX),
        terminal=TerminalTarget.NEW_TAB,
        hotkeys=KEYS,
    )

    assert draft.against(changed, SAVED, "main") == changed
    assert not draft.is_empty(changed)


def test_unpinning_the_folder_is_a_change_of_its_own() -> None:
    last_used = SettingsDraft(folder=FolderPin(folder=None))

    assert draft.against(last_used, SAVED, "main") == last_used
    assert draft.apply_to(last_used, SAVED).pinned_folder is None
    assert draft.apply_to(draft.NONE, SAVED).pinned_folder == SITE


def test_the_view_by_number_is_a_choice_of_its_own() -> None:
    saved = dataclasses.replace(SAVED, subscription_view=TileMode.TWO_ROWS)
    by_number = SettingsDraft(view=ViewChoice(mode=None))

    assert draft.against(by_number, saved, "main") == by_number
    assert draft.apply_to(by_number, saved).subscription_view is None
    assert draft.is_empty(draft.against(SettingsDraft(view=ViewChoice(mode=TileMode.TWO_ROWS)), saved, "main"))
    listed = draft.apply_to(SettingsDraft(view=ViewChoice(mode=TileMode.LIST)), saved)
    assert listed.subscription_view == TileMode.LIST


def test_tile_looks_equal_to_the_saved_ones_leave_the_draft() -> None:
    saved = dataclasses.replace(SAVED, tiles=looks(("work", HIDDEN)))
    changed = SettingsDraft(tiles=looks(("work", HIDDEN), ("main", tile_looks.DEFAULT_LOOK), ("codex", GREEN)))

    left = draft.against(changed, saved, "main")

    assert left.tiles == looks(("codex", GREEN))
    assert draft.is_empty(draft.against(SettingsDraft(tiles=looks(("main", tile_looks.DEFAULT_LOOK))), saved, "main"))


def test_showing_a_hidden_tile_again_is_saved_over_the_saved_looks() -> None:
    saved = dataclasses.replace(SAVED, tiles=looks(("work", HIDDEN), ("main", RED)))
    changed = draft.against(SettingsDraft(tiles=looks(("work", tile_looks.DEFAULT_LOOK))), saved, "main")

    applied = draft.apply_to(changed, saved)

    assert not draft.is_empty(changed)
    assert applied.tiles == looks(("main", RED))


def test_history_folders_equal_to_the_saved_ones_are_no_change() -> None:
    saved = dataclasses.replace(SAVED, history=history.pin(history.NONE, SITE))
    same = SettingsDraft(history=history.pin(history.NONE, "/home/user/PROJECTS/site/"))
    hidden = SettingsDraft(history=history.hide(history.NONE, "/tmp/scratch"))

    assert draft.is_empty(draft.against(same, saved, "main"))
    assert draft.against(hidden, saved, "main") == hidden
    assert draft.apply_to(hidden, saved).history == history.hide(history.NONE, "/tmp/scratch")


def test_saving_puts_every_change_into_the_config_at_once() -> None:
    changed = SettingsDraft(
        language=Language.RU,
        default=DefaultChoice(id="antigravity", agent=AgentKind.ANTIGRAVITY),
        folder=FolderPin(folder="/home/user/projects/other"),
        terminal=TerminalTarget.NEW_TAB,
        hotkeys=KEYS,
    )

    applied = draft.apply_to(changed, SAVED)

    assert applied.language == Language.RU
    assert applied.default_agent == AgentKind.ANTIGRAVITY
    assert applied.pinned_folder == "/home/user/projects/other"
    assert applied.terminal == TerminalTarget.NEW_TAB
    assert applied.hotkeys == KEYS
    assert applied.home == SAVED.home


def test_a_drafted_look_shows_over_the_saved_one() -> None:
    saved = dataclasses.replace(SAVED, tiles=looks(("work", HIDDEN), ("main", RED)))
    changed = SettingsDraft(tiles=looks(("work", GREEN)))

    assert draft.look_of(changed, saved, "work") == GREEN
    assert draft.look_of(changed, saved, "main") == RED
    assert draft.look_of(draft.NONE, saved, "codex") == tile_looks.DEFAULT_LOOK


def test_launch_configurations_equal_to_the_saved_ones_are_no_change() -> None:
    saved = dataclasses.replace(SAVED, launch_configs=launch_presets.all_presets())
    same = SettingsDraft(launch=launch_presets.all_presets())
    changed = SettingsDraft(launch=launch.with_agent(saved.launch_configs, AgentKind.CODEX, launch.AGENT_CONFIGS_NONE))

    assert draft.is_empty(draft.against(same, saved, "main"))
    assert draft.against(changed, saved, "main") == changed
    applied = draft.apply_to(changed, saved)
    assert launch.is_empty(launch.configs_for(applied.launch_configs, AgentKind.CODEX))


# FolderChoicesTests


def test_the_start_list_begins_with_the_default_folder_without_repeats() -> None:
    used = dataclasses.replace(DEFAULTS, last_folder=SITE)

    assert draft.start_in(used, [SHOP, "/home/user/projects/SITE"]) == (SITE, SHOP)


def test_a_pinned_folder_comes_first_and_the_last_one_stays_in_the_list() -> None:
    used = dataclasses.replace(DEFAULTS, pinned_folder=SHOP, last_folder=IMPORTER)

    assert draft.start_in(used, [SITE, SHOP]) == (SHOP, IMPORTER, SITE)


def test_without_any_folder_the_start_list_is_home() -> None:
    assert draft.start_in(DEFAULTS, []) == (HOME,)


def test_folders_to_pin_are_the_pinned_the_last_and_the_recent_ones() -> None:
    used = dataclasses.replace(DEFAULTS, pinned_folder=SHOP, last_folder=IMPORTER)

    assert draft.to_pin(used, [SITE, SHOP]) == (SHOP, IMPORTER, SITE)


def test_home_is_no_folder_to_pin_unless_it_was_used() -> None:
    assert draft.to_pin(DEFAULTS, []) == ()
    assert draft.to_pin(DEFAULTS, [HOME]) == (HOME,)


def test_folders_compare_without_case() -> None:
    assert draft.same_folder("/home/user/Projects/Site", "/home/user/projects/site")
    assert not draft.same_folder(SITE, SHOP)
    assert not draft.same_folder(SITE, None)


def test_hidden_folders_leave_the_menus_but_never_the_default_one() -> None:
    saved = dataclasses.replace(
        DEFAULTS, pinned_folder=SITE, last_folder=SHOP, hidden_folders=hidden_folders.create([SITE, f"{SHOP}/"])
    )

    assert draft.start_in(saved, [IMPORTER, "/HOME/USER/PROJECTS/SHOP"]) == (SITE, IMPORTER)
    assert draft.to_pin(saved, [IMPORTER]) == (SITE, IMPORTER)
    assert draft.known(saved, [IMPORTER]) == (SITE, SHOP, IMPORTER)


def test_hidden_folders_and_telemetry_equal_to_the_saved_ones_are_no_change() -> None:
    saved = dataclasses.replace(SAVED, hidden_folders=("/tmp",), telemetry=("codex-analytics",))
    same = SettingsDraft(hidden=("/TMP/",), telemetry=("codex-analytics",))
    changed = SettingsDraft(hidden=(), telemetry=())

    assert draft.is_empty(draft.against(same, saved, None))
    assert draft.against(changed, saved, None) == changed
    assert draft.apply_to(changed, saved).hidden_folders == ()
    assert draft.apply_to(changed, saved).telemetry == ()
