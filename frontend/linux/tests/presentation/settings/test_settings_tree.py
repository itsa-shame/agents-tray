"""The settings tree (UI.Tests/Components/Settings/SettingsTreeTests.cs)."""

from __future__ import annotations

from agents_toolkit.presentation.settings import settings_tree
from agents_toolkit.presentation.settings.page_ids import SettingsPageId, TerminalSetting

FULL = settings_tree.nodes_for(TerminalSetting.WINDOWS_TERMINAL, True)
PLAIN = settings_tree.nodes_for(TerminalSetting.NONE, False)


def _node(page: SettingsPageId) -> tuple[SettingsPageId | None, int, bool]:
    node = next(node for node in FULL if node.page == page)
    return node.parent, node.depth, node.is_group


def test_the_tree_lists_sections_before_their_pages_and_follows_what_the_platform_has() -> None:
    assert [node.page for node in FULL] == [
        SettingsPageId.APPEARANCE,
        SettingsPageId.LANGUAGE,
        SettingsPageId.TILES,
        SettingsPageId.SYSTEM,
        SettingsPageId.AGENTS,
        SettingsPageId.SUBSCRIPTIONS,
        SettingsPageId.VERSIONS,
        SettingsPageId.CONFIGURATIONS,
        SettingsPageId.TELEMETRY,
        SettingsPageId.MEMORY,
        SettingsPageId.TOOLKIT,
        SettingsPageId.MCP,
        SettingsPageId.MACHINES,
        SettingsPageId.LAUNCH,
        SettingsPageId.METHOD,
        SettingsPageId.FOLDERS,
        SettingsPageId.TERMINAL,
        SettingsPageId.HISTORY,
        SettingsPageId.SHORTCUTS,
    ]
    assert [node.page for node in PLAIN] == [
        SettingsPageId.APPEARANCE,
        SettingsPageId.LANGUAGE,
        SettingsPageId.TILES,
        SettingsPageId.SYSTEM,
        SettingsPageId.AGENTS,
        SettingsPageId.SUBSCRIPTIONS,
        SettingsPageId.VERSIONS,
        SettingsPageId.CONFIGURATIONS,
        SettingsPageId.TELEMETRY,
        SettingsPageId.MEMORY,
        SettingsPageId.TOOLKIT,
        SettingsPageId.MCP,
        SettingsPageId.MACHINES,
        SettingsPageId.LAUNCH,
        SettingsPageId.METHOD,
        SettingsPageId.FOLDERS,
        SettingsPageId.HISTORY,
    ]


def test_linux_has_the_emulator_page_under_launch_instead_of_windows_terminal() -> None:
    linux = settings_tree.nodes_for(TerminalSetting.EMULATOR, False)

    assert settings_tree.path(linux, SettingsPageId.TERMINAL_APP) == (
        SettingsPageId.LAUNCH,
        SettingsPageId.TERMINAL_APP,
    )
    assert settings_tree.find(linux, SettingsPageId.TERMINAL) is None
    assert settings_tree.find(FULL, SettingsPageId.TERMINAL_APP) is None


def test_sections_are_groups_one_level_above_their_pages() -> None:
    assert _node(SettingsPageId.LANGUAGE) == (SettingsPageId.APPEARANCE, 1, False)
    assert _node(SettingsPageId.APPEARANCE) == (None, 0, True)
    assert _node(SettingsPageId.AGENTS) == (None, 0, True)
    assert _node(SettingsPageId.SUBSCRIPTIONS) == (SettingsPageId.AGENTS, 1, False)


def test_the_path_runs_from_the_top_section_to_the_page() -> None:
    assert settings_tree.path(FULL, SettingsPageId.LANGUAGE) == (SettingsPageId.APPEARANCE, SettingsPageId.LANGUAGE)
    assert settings_tree.path(FULL, SettingsPageId.TERMINAL) == (SettingsPageId.LAUNCH, SettingsPageId.TERMINAL)
    assert settings_tree.path(FULL, SettingsPageId.VERSIONS) == (SettingsPageId.AGENTS, SettingsPageId.VERSIONS)
    assert settings_tree.path(FULL, SettingsPageId.HISTORY) == (SettingsPageId.HISTORY,)
    assert settings_tree.path(FULL, SettingsPageId.MACHINES) == (SettingsPageId.MACHINES,)
    assert settings_tree.path(PLAIN, SettingsPageId.TERMINAL) == ()


def test_a_section_lists_the_pages_under_it() -> None:
    assert settings_tree.children(FULL, SettingsPageId.LAUNCH) == (
        SettingsPageId.METHOD,
        SettingsPageId.FOLDERS,
        SettingsPageId.TERMINAL,
    )
    assert settings_tree.children(PLAIN, SettingsPageId.LAUNCH) == (SettingsPageId.METHOD, SettingsPageId.FOLDERS)
    assert settings_tree.children(FULL, SettingsPageId.AGENTS) == (
        SettingsPageId.SUBSCRIPTIONS,
        SettingsPageId.VERSIONS,
        SettingsPageId.CONFIGURATIONS,
        SettingsPageId.TELEMETRY,
        SettingsPageId.MEMORY,
        SettingsPageId.TOOLKIT,
        SettingsPageId.MCP,
    )
    assert settings_tree.children(FULL, SettingsPageId.HISTORY) == ()


def test_ancestors_run_from_the_parent_up() -> None:
    assert settings_tree.ancestors(FULL, SettingsPageId.SYSTEM) == (SettingsPageId.APPEARANCE,)
    assert settings_tree.ancestors(FULL, SettingsPageId.SHORTCUTS) == ()


def test_the_first_page_with_settings_opens_by_default() -> None:
    assert settings_tree.first_page(FULL) == SettingsPageId.LANGUAGE
