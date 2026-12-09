"""Settings › Launch › Method (SettingsViewModel.Methods.cs, MethodsPage.cs; MethodsPageTests.cs)."""

from __future__ import annotations

from agents_tray.domain import launch_methods
from agents_tray.presentation.settings import methods_page
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol.models import (
    AgentKind,
    HelperInstallOutcome,
    Language,
    LaunchApp,
    LaunchAppKind,
    LaunchAppsSnapshot,
    LaunchHelperState,
    StopAction,
)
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

T = texts_for(Language.EN)
APPS = LaunchAppsSnapshot(
    apps=(
        LaunchApp(
            id=launch_methods.LINUX_TERMINAL,
            kind=LaunchAppKind.TERMINAL,
            name="kitty",
            path="/usr/bin/kitty",
            helper=LaunchHelperState.NOT_NEEDED,
        ),
        LaunchApp(
            id="foot",
            kind=LaunchAppKind.TERMINAL,
            name="foot",
            path="/usr/bin/foot",
            helper=LaunchHelperState.NOT_NEEDED,
        ),
        LaunchApp(
            id="vscode",
            kind=LaunchAppKind.VS_CODE,
            name="Visual Studio Code",
            path="/usr/bin/code",
            version="1.106.0",
            helper=LaunchHelperState.INSTALLED,
        ),
        LaunchApp(
            id="webstorm",
            kind=LaunchAppKind.JET_BRAINS,
            name="WebStorm 2026.3",
            path="/opt/webstorm/bin/webstorm",
            version="2026.3",
            helper=LaunchHelperState.MISSING,
        ),
    ),
    system_id=launch_methods.LINUX_TERMINAL,
)


def test_the_system_terminal_is_checked_while_no_default_is_chosen_and_an_ide_without_the_plugin_offers_it() -> None:
    rows = methods_page.rows(APPS, launch_methods.NONE, T, frozenset(), {})

    assert rows[0].is_default
    assert rows[0].name == "Terminal (kitty)"
    assert rows[0].detail.startswith("system · ")
    assert not rows[2].show_install
    assert rows[3].show_install and rows[3].install_text == T.install_plugin
    assert rows[3].helper_text == T.method_plugin_missing


def test_a_chosen_ide_without_the_plugin_blocks_saving() -> None:
    assert methods_page.blocked_by(APPS, launch_methods.with_default(launch_methods.NONE, "vscode")) is None
    blocked = methods_page.blocked_by(APPS, launch_methods.with_default(launch_methods.NONE, "webstorm"))
    assert blocked is not None and blocked.id == "webstorm"
    by_subscription = launch_methods.with_subscription(launch_methods.NONE, AgentKind.CODEX, "team", "webstorm")
    assert methods_page.blocked_by(APPS, by_subscription) is not None
    assert methods_page.blocked_by(None, launch_methods.with_default(launch_methods.NONE, "webstorm")) is None


def test_a_subscription_s_select_carries_its_agent_id_and_choice() -> None:
    methods = launch_methods.with_subscription(launch_methods.NONE, AgentKind.CLAUDE, "work", "gone-app")
    row = methods_page.subscription_rows((WORK,), APPS, methods, T)[0]

    assert row.key == "claude:work"
    assert row.selected == "claude:work|gone-app"
    assert row.name == "Claude · Work"
    assert row.options[0].text == "Default (Terminal (kitty))"
    assert row.options[4].text == "WebStorm 2026.3 (plugin needed)"
    assert row.options[-1].text == "gone-app"
    assert methods_page.parse_choice(row.selected) == (AgentKind.CLAUDE, "work", "gone-app")
    assert methods_page.parse_choice(row.options[0].value) == (AgentKind.CLAUDE, "work", None)
    assert methods_page.parse_choice("nonsense") is None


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
        assert len(view_model.subscription_method_rows) == 3

        view_model.choose_default_method("webstorm")

        assert view_model.is_method_blocked
        assert not view_model.can_save and not view_model.can_apply
        assert (
            view_model.method_blocked_text == "Install the plugin of WebStorm 2026.3 to save, or choose another method."
        )
        view_model.ok()
        assert opened.actions.applied == [] and opened.closes == []

        view_model.choose_default_method("vscode")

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
        assert opened.actions.named("launch_apps") == [(True,), (True,)]

    run(scenario)


def test_the_system_terminal_is_stored_as_no_default() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened)
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)

        view_model.choose_default_method("foot")
        view_model.choose_default_method(launch_methods.LINUX_TERMINAL)

        assert view_model.can_apply is False  # back to the saved settings: nothing drafted

    run(scenario)


def test_a_subscription_s_select_drafts_its_own_method_and_ok_saves_it() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened, tiles=(MAIN, WORK))
        view_model = opened.view_model
        view_model.show_launch_apps(APPS)
        main = view_model.subscription_method_rows[0]

        view_model.choose_subscription_method(main.key + methods_page.CHOICE_SEPARATOR + "foot")

        assert view_model.subscription_method_rows[0].selected == main.key + methods_page.CHOICE_SEPARATOR + "foot"
        assert view_model.can_apply
        view_model.ok()
        saved = opened.actions.applied[-1].methods
        assert saved is not None and saved.default_id is None
        assert [(choice.account_id, choice.app_id) for choice in saved.subscriptions] == [("main", "foot")]

    run(scenario)


def test_the_stop_action_is_drafted_and_ok_saves_it() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(apps=APPS))
        show(opened)
        view_model = opened.view_model

        assert view_model.stop_closes_tab and not view_model.stop_closes_window
        view_model.choose_stop_action(StopAction.CLOSE_WINDOW)

        assert view_model.stop_closes_window and view_model.can_apply
        view_model.ok()
        assert opened.actions.applied[-1].stop == StopAction.CLOSE_WINDOW

    run(scenario)
