"""What Settings › Launch › Method shows (MethodsPage.cs; MethodsPageTests.cs)."""

from __future__ import annotations

import dataclasses

from agents_toolkit.domain import launch_methods
from agents_toolkit.presentation.settings import methods_page
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import AgentKind, Language, LaunchHelperState
from presentation.settings.method_apps import APPS
from presentation.settings.settings_fakes import WORK

T = texts_for(Language.EN)


def test_all_subscriptions_check_the_system_terminal_while_no_default_is_chosen() -> None:
    rows = methods_page.rows(APPS, launch_methods.NONE, methods_page.ALL_SCOPE, T, frozenset(), {})

    assert [row.id for row in rows] == [launch_methods.LINUX_TERMINAL, "foot", "vscode", "webstorm"]
    assert rows[0].is_default
    assert rows[0].name == "Terminal (kitty)"
    assert rows[0].tag == T.method_system_tag
    assert rows[0].detail == "system · /usr/bin/kitty"
    assert rows[1].needs_no_plugin and not rows[1].has_helper_text
    assert rows[2].version == "1.106.0"
    assert rows[2].has_helper_text and rows[2].helper_text == T.method_plugin_installed
    assert rows[3].show_install and not rows[3].has_helper_text and not rows[3].needs_no_plugin
    assert rows[3].install_text == T.install_plugin
    assert [row.is_default for row in rows].count(True) == 1


def test_an_outdated_plugin_offers_the_update_and_an_install_in_progress_says_so() -> None:
    apps = dataclasses.replace(
        APPS,
        apps=tuple(
            dataclasses.replace(app, helper=LaunchHelperState.OUTDATED) if app.id == "vscode" else app
            for app in APPS.apps
        ),
    )
    note = "Restart WebStorm 2026.3 to load the plugin."
    rows = methods_page.rows(
        apps, launch_methods.NONE, methods_page.ALL_SCOPE, T, frozenset({"webstorm"}), {"webstorm": note}
    )

    assert rows[2].show_install and rows[2].install_text == T.update_plugin and rows[2].can_install
    assert rows[3].install_text == T.installing_plugin and not rows[3].can_install
    assert rows[3].note == note and rows[3].has_note


def test_an_ide_that_has_not_loaded_the_plugin_asks_for_a_restart_in_place_of_its_state() -> None:
    apps = dataclasses.replace(
        APPS,
        apps=tuple(
            dataclasses.replace(app, helper=LaunchHelperState.INSTALLED, restart_pending=True)
            if app.id == "webstorm"
            else app
            for app in APPS.apps
        ),
    )
    rows = methods_page.rows(apps, launch_methods.NONE, methods_page.ALL_SCOPE, T, frozenset(), {})
    webstorm = rows[3]

    assert webstorm.show_restart
    assert webstorm.restart_text == T.restart_needed == "Restart needed"
    assert webstorm.restart_tip == "Restart WebStorm 2026.3 to load the plugin."
    assert not webstorm.has_helper_text and not webstorm.show_install and not webstorm.needs_no_plugin
    assert not any(row.show_restart for row in rows[:3])  # the others: no restart pending
    assert rows[2].has_helper_text


def test_a_restart_waits_behind_an_install_the_ide_still_lacks() -> None:
    # A newer plugin than the one waiting for the restart: the button comes first.
    apps = dataclasses.replace(
        APPS,
        apps=tuple(
            dataclasses.replace(app, helper=LaunchHelperState.OUTDATED, restart_pending=True)
            if app.id == "webstorm"
            else app
            for app in APPS.apps
        ),
    )
    webstorm = methods_page.rows(apps, launch_methods.NONE, methods_page.ALL_SCOPE, T, frozenset(), {})[3]

    assert webstorm.show_install and not webstorm.show_restart and not webstorm.has_helper_text


def test_a_subscription_s_table_shows_the_restart_too_and_default_has_none() -> None:
    apps = dataclasses.replace(
        APPS,
        apps=tuple(
            dataclasses.replace(app, helper=LaunchHelperState.INSTALLED, restart_pending=True)
            if app.id == "webstorm"
            else app
            for app in APPS.apps
        ),
    )
    rows = methods_page.rows(
        apps, launch_methods.NONE, methods_page.key_of(AgentKind.CLAUDE, "work"), T, frozenset(), {}
    )

    assert not rows[0].show_restart and rows[0].restart_tip == ""
    assert rows[-1].id == "webstorm" and rows[-1].show_restart


def test_a_subscription_starts_with_default_then_the_apps_and_keeps_a_choice_this_computer_lacks() -> None:
    methods = launch_methods.with_subscription(
        launch_methods.with_default(launch_methods.NONE, "vscode"), AgentKind.CLAUDE, "work", "gone-app"
    )
    rows = methods_page.rows(APPS, methods, methods_page.key_of(AgentKind.CLAUDE, "work"), T, frozenset(), {})

    assert rows[0].id == methods_page.INHERIT_ROW_ID
    assert rows[0].name == "Default (Visual Studio Code)"
    assert rows[0].is_none and not rows[0].is_default and rows[0].app is None
    assert rows[0].needs_no_plugin
    assert rows[-1].id == "gone-app" and rows[-1].is_default and rows[-1].is_none
    assert [row.is_default for row in rows].count(True) == 1


def test_a_subscription_without_its_own_method_checks_default() -> None:
    rows = methods_page.rows(
        APPS, launch_methods.NONE, methods_page.key_of(AgentKind.CLAUDE, "work"), T, frozenset(), {}
    )

    assert rows[0].is_default
    assert rows[0].name == "Default (Terminal (kitty))"
    assert len(rows) == len(APPS.apps) + 1


def test_the_select_lists_all_subscriptions_first_then_each_by_its_key() -> None:
    options = methods_page.scope_options((WORK,), T)

    assert options[0].value == methods_page.ALL_SCOPE and options[0].text == T.method_scope_all
    assert options[1].value == "claude:work" and options[1].text == "Claude · Work"
    assert methods_page.parse_key("claude:work") == (AgentKind.CLAUDE, "work")
    assert methods_page.parse_key(methods_page.ALL_SCOPE) is None
    assert methods_page.parse_key("nonsense") is None
    assert methods_page.parse_key("claude:") is None
    assert methods_page.parse_key("nobody:work") is None


def test_a_chosen_ide_without_the_plugin_blocks_saving() -> None:
    assert methods_page.blocked_by(APPS, launch_methods.with_default(launch_methods.NONE, "vscode")) is None
    blocked = methods_page.blocked_by(APPS, launch_methods.with_default(launch_methods.NONE, "webstorm"))
    assert blocked is not None and blocked.id == "webstorm"
    by_subscription = launch_methods.with_subscription(launch_methods.NONE, AgentKind.CODEX, "team", "webstorm")
    assert methods_page.blocked_by(APPS, by_subscription) is not None
    assert methods_page.blocked_by(None, launch_methods.with_default(launch_methods.NONE, "webstorm")) is None


def test_an_ide_without_the_plugin_says_so_in_a_menu() -> None:
    webstorm = next(app for app in APPS.apps if app.id == "webstorm")
    vscode = next(app for app in APPS.apps if app.id == "vscode")

    assert methods_page.option_text(webstorm, T) == "WebStorm 2026.3 (plugin needed)"
    assert methods_page.option_text(vscode, T) == "Visual Studio Code"
