"""The settings' tree, tabs, breadcrumbs, back / forward and search (SettingsViewModel.Navigation.cs, .Search.cs).

C# has no tests of the view model; these follow its comments."""

from __future__ import annotations

from agents_toolkit.presentation.card.settings_port import CardSettings
from agents_toolkit.presentation.settings.page_ids import SettingsPageId, TerminalSetting
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from presentation.settings.settings_fakes import open_settings, run, settle, show

LINUX_PAGES = [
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
    SettingsPageId.TERMINAL_APP,
    SettingsPageId.HISTORY,
]


def test_the_view_model_is_what_the_card_and_the_controller_call() -> None:
    async def scenario() -> None:
        settings: CardSettings = open_settings().view_model
        assert isinstance(settings, SettingsViewModel)

    run(scenario)


def test_linux_opens_on_the_language_page_without_the_shortcuts_page() -> None:
    async def scenario() -> None:
        view_model = open_settings().view_model

        assert [item.page for item in view_model.nav] == LINUX_PAGES
        assert view_model.selected_page == SettingsPageId.LANGUAGE
        assert view_model.is_language_page
        assert not view_model.is_shortcuts_page
        assert view_model.section_crumb is not None and view_model.section_crumb.title == "Appearance & Behavior"
        assert view_model.page_crumb is not None and view_model.page_crumb.title == "Language"
        assert view_model.has_section_crumb
        assert [item.page for item in view_model.tabs] == [page for page in LINUX_PAGES if page not in _SECTIONS]
        assert [item.is_selected for item in view_model.nav if item.page == SettingsPageId.LANGUAGE] == [True]

    run(scenario)


_SECTIONS = (SettingsPageId.APPEARANCE, SettingsPageId.AGENTS, SettingsPageId.LAUNCH)


def test_back_and_forward_go_through_the_pages_shown() -> None:
    async def scenario() -> None:
        view_model = open_settings().view_model
        heard: list[str] = []
        view_model.watch_all(heard.append)

        view_model.select_page(SettingsPageId.HISTORY)
        assert view_model.is_history_page and view_model.can_go_back and not view_model.can_go_forward
        assert {"selected_page", "is_history_page", "can_go_back", "nav", "page_crumb"} <= set(heard)
        assert not view_model.has_section_crumb

        view_model.go_back()
        assert view_model.selected_page == SettingsPageId.LANGUAGE
        assert view_model.can_go_forward and not view_model.can_go_back

        view_model.go_forward()
        assert view_model.selected_page == SettingsPageId.HISTORY
        view_model.select_page(SettingsPageId.FOLDERS)
        assert not view_model.can_go_forward

    run(scenario)


def test_a_closed_section_hides_its_pages_until_one_of_them_is_selected() -> None:
    async def scenario() -> None:
        view_model = open_settings().view_model

        view_model.tap_chevron(SettingsPageId.AGENTS)
        pages = [item.page for item in view_model.nav]
        assert SettingsPageId.AGENTS in pages and SettingsPageId.VERSIONS not in pages
        agents = next(item for item in view_model.nav if item.page == SettingsPageId.AGENTS)
        assert not agents.is_expanded and agents.is_top_level

        view_model.show_page(SettingsPageId.CONFIGURATIONS)
        assert SettingsPageId.VERSIONS in [item.page for item in view_model.nav]
        assert view_model.is_configurations_page

        view_model.tap_chevron(SettingsPageId.FOLDERS)
        assert view_model.is_folders_page

    run(scenario)


def test_a_section_s_page_links_to_the_pages_under_it() -> None:
    async def scenario() -> None:
        view_model = open_settings().view_model

        view_model.select_page(SettingsPageId.AGENTS)

        assert view_model.is_group_page
        assert [item.page for item in view_model.links] == [
            SettingsPageId.SUBSCRIPTIONS,
            SettingsPageId.VERSIONS,
            SettingsPageId.CONFIGURATIONS,
            SettingsPageId.TELEMETRY,
            SettingsPageId.MEMORY,
            SettingsPageId.TOOLKIT,
            SettingsPageId.MCP,
        ]

    run(scenario)


def test_a_search_moves_to_its_first_hit_and_marks_it() -> None:
    async def scenario() -> None:
        view_model = open_settings().view_model
        view_model.toggle_section(SettingsPageId.LAUNCH)

        view_model.query = "emulator"

        assert view_model.selected_page == SettingsPageId.TERMINAL_APP
        assert view_model.is_terminal_app_page
        # A search opens every section.
        assert [item.page for item in view_model.nav] == [SettingsPageId.LAUNCH, SettingsPageId.TERMINAL_APP]
        assert view_model.highlight.terminal_app
        assert view_model.has_results

    run(scenario)


def test_a_search_that_finds_nothing_shows_no_page() -> None:
    async def scenario() -> None:
        view_model = open_settings().view_model

        view_model.query = "xyzzy"

        assert view_model.has_no_results
        assert view_model.nav == ()
        assert not view_model.is_language_page and not view_model.is_group_page
        view_model.query = ""
        assert view_model.has_results and view_model.is_language_page

    run(scenario)


def test_closing_forgets_the_search_and_the_history_but_keeps_the_page() -> None:
    async def scenario() -> None:
        opened = open_settings()
        view_model = opened.view_model
        show(opened)
        view_model.select_page(SettingsPageId.HISTORY)
        view_model.query = "folders"

        view_model.closed()

        assert view_model.query == ""
        assert not view_model.can_go_back
        assert view_model.selected_page == SettingsPageId.HISTORY
        await settle()

    run(scenario)


def test_windows_has_the_terminal_and_shortcuts_pages() -> None:
    async def scenario() -> None:
        view_model = open_settings(terminal=TerminalSetting.WINDOWS_TERMINAL, show_hotkeys=True).view_model

        pages = [item.page for item in view_model.nav]
        assert SettingsPageId.TERMINAL in pages and SettingsPageId.SHORTCUTS in pages
        assert SettingsPageId.TERMINAL_APP not in pages
        view_model.select_page(SettingsPageId.SHORTCUTS)
        assert view_model.is_shortcuts_page
        view_model.select_page(SettingsPageId.TERMINAL)
        assert view_model.is_terminal_page

    run(scenario)
