"""Settings › Launch › Method (SettingsViewModel.Methods.cs)."""

from __future__ import annotations

from agents_toolkit.domain import launch_methods
from agents_toolkit.presentation.settings import methods_page
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.protocol.models import AgentKind, AgentSessions, HelperInstallOutcome, LaunchHelperState, StopAction
from presentation.settings.method_apps import APPS
from presentation.settings.settings_fakes import (
    CODEX,
    MAIN,
    WORK,
    FakeSettingsActions,
    open_settings,
    run,
    settle,
    show,
)

MAIN_KEY = methods_page.key_of(AgentKind.CLAUDE, "main")


def test_the_page_asks_for_the_apps_and_ok_waits_while_a_chosen_ide_lacks_the_plugin() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened, tiles=(MAIN, WORK, CODEX))
        view_model = opened.view_model

        view_model.select_page(SettingsPageId.METHOD)
        await settle()

        assert opened.actions.named("launch_apps") == [(True,)]
        assert [row.id for row in view_model.method_rows] == [
            launch_methods.LINUX_TERMINAL,
            "foot",
            "vscode",
            "webstorm",
        ]
        assert [option.value for option in view_model.method_scope_options] == [
            methods_page.ALL_SCOPE,
            "claude:main",
            "claude:work",
            "codex:codex",
        ]
        assert view_model.selected_method_scope == methods_page.ALL_SCOPE

        view_model.choose_method("webstorm")

        assert view_model.is_method_blocked
        assert not view_model.can_save and not view_model.can_apply
        assert (
            view_model.method_blocked_text == "Install the plugin of WebStorm 2026.3 to save, or choose another method."
        )
        view_model.ok()
        assert opened.actions.applied == [] and opened.closes == []

        view_model.choose_method("vscode")

        assert view_model.can_save and view_model.can_apply
        view_model.apply_draft()
        saved = opened.actions.applied[-1].methods
        assert saved is not None and saved.default_id == "vscode"

    run(scenario)


def test_installing_the_plugin_notes_the_restart_and_reads_the_apps_again() -> None:
    async def scenario() -> None:
        opened = open_settings(
            FakeSettingsActions(
                apps=APPS,
                helper_outcome=HelperInstallOutcome(state=LaunchHelperState.INSTALLED, restart_needed=True),
            )
        )
        show(opened)
        view_model = opened.view_model
        view_model.select_page(SettingsPageId.METHOD)
        await settle()

        view_model.install_helper("webstorm")
        assert view_model.method_rows[3].is_installing
        await settle()
        await settle()

        assert opened.actions.named("install_helper") == [("webstorm",)]
        assert view_model.method_rows[3].note == "Restart WebStorm 2026.3 to load the plugin."
        assert view_model.method_notes == "Restart WebStorm 2026.3 to load the plugin."
        assert view_model.has_method_notes
        assert opened.actions.named("launch_apps") == [(True,), (True,)]

    run(scenario)


def test_the_system_terminal_is_stored_as_no_default() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened)
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)

        view_model.choose_method("foot")
        view_model.choose_method(launch_methods.LINUX_TERMINAL)

        assert view_model.can_apply is False  # back to the saved settings: nothing drafted

    run(scenario)


def test_picking_a_subscription_shows_its_own_table_and_a_radio_drafts_its_method() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened, tiles=(MAIN, WORK))
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)
        assert view_model.method_choice_column == view_model.t.column_default
        assert view_model.method_table_help == view_model.t.method_help

        view_model.choose_method_scope(MAIN_KEY)

        assert view_model.selected_method_scope == MAIN_KEY
        assert view_model.method_choice_column == view_model.t.method_column_chosen
        assert view_model.method_table_help == view_model.t.method_subscriptions_help
        assert view_model.method_rows[0].id == methods_page.INHERIT_ROW_ID and view_model.method_rows[0].is_default

        view_model.choose_method("foot")

        assert [row.id for row in view_model.method_rows if row.is_default] == ["foot"]
        assert view_model.can_apply
        view_model.ok()
        saved = opened.actions.applied[-1].methods
        assert saved is not None and saved.default_id is None
        assert [(choice.account_id, choice.app_id) for choice in saved.subscriptions] == [("main", "foot")]

    run(scenario)


def test_default_clears_a_subscription_s_own_method() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened, tiles=(MAIN, WORK))
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)
        view_model.choose_method_scope(MAIN_KEY)
        view_model.choose_method("foot")

        view_model.choose_method(methods_page.INHERIT_ROW_ID)

        assert view_model.method_rows[0].is_default
        assert not view_model.can_apply  # back to the saved settings

    run(scenario)


def test_a_tile_s_edit_opens_its_subscription_and_closing_returns_to_all() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened, tiles=(MAIN, WORK))
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)

        view_model.show_methods_of(AgentKind.CLAUDE, "work")

        assert view_model.selected_method_scope == "claude:work"
        assert view_model.method_rows[0].id == methods_page.INHERIT_ROW_ID
        view_model.closed()
        assert view_model.selected_method_scope == methods_page.ALL_SCOPE

    run(scenario)


def test_a_subscription_that_is_gone_falls_back_to_all() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened, tiles=(MAIN, WORK))
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)
        view_model.choose_method_scope("claude:work")

        show(opened, tiles=(MAIN,))

        assert view_model.selected_method_scope == methods_page.ALL_SCOPE
        assert view_model.method_rows[0].id == launch_methods.LINUX_TERMINAL

    run(scenario)


def test_the_stop_action_is_drafted_and_ok_saves_it() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened)
        view_model = opened.view_model

        assert [option.value for option in view_model.stop_options] == [StopAction.CLOSE_TAB, StopAction.CLOSE_WINDOW]
        assert view_model.selected_stop == StopAction.CLOSE_TAB
        view_model.choose_stop_action(StopAction.CLOSE_WINDOW)

        assert view_model.selected_stop == StopAction.CLOSE_WINDOW and view_model.can_apply
        view_model.ok()
        assert opened.actions.applied[-1].stop == StopAction.CLOSE_WINDOW

    run(scenario)


def test_what_agents_may_do_is_off_until_ticked_and_each_box_is_its_own() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened)
        view_model = opened.view_model

        assert not view_model.agents_open_sessions and not view_model.agents_run_headless
        view_model.toggle_agents_run_headless()
        view_model.toggle_agents_open_sessions()
        view_model.toggle_agents_run_headless()

        assert view_model.agents_open_sessions and not view_model.agents_run_headless
        view_model.ok()
        assert opened.actions.applied[-1].agent_sessions == AgentSessions(open=True, headless=False)

    run(scenario)
