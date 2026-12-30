"""The agents page's browser profile (the Windows client's SettingsViewModel.Browsers.cs; docs/chrome-profiles/PLAN.md):
the select for the selected subscription of this computer, Open browser, New profile and the help."""

from __future__ import annotations

from agents_toolkit.protocol.models import (
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    SubscriptionBrowser,
)
from presentation.settings.settings_fakes import (
    CODEX,
    MAIN,
    WORK,
    FakeSettingsActions,
    open_settings,
    run,
    saved_config,
    settle,
    show,
    tile,
)

PROFILE_2 = BrowserProfile(browser=BrowserKind.CHROME, folder="Profile 2")
SAVED = saved_config(browsers=(SubscriptionBrowser(account_id="work", profile=PROFILE_2),))
SERVER_TILE = tile("main", "Main", machine_id="build-server", machine_name="build box")


def test_the_section_shows_for_a_subscription_of_this_computer_and_reads_the_browsers_once() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, WORK))
        view_model = opened.view_model
        assert not view_model.show_browser

        view_model.select_row("work")
        await settle()

        assert view_model.show_browser and not view_model.has_no_browsers
        assert [option.value for option in view_model.browser_options] == ["", "chrome/Default", "chrome/Profile 2"]
        assert view_model.browser_options[2].text.endswith("Claude in Chrome")
        assert "CLAUDE_CODE_ENABLE_CFC" in view_model.browser_help
        assert view_model.selected_browser_option == "" and not view_model.can_open_browser
        assert view_model.can_create_browser_profile
        view_model.select_row("main")
        assert len(actions.named("list_browsers")) == 1

    run(scenario)


def test_a_saved_profile_is_selected_and_opened() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, SAVED)
        view_model = opened.view_model
        view_model.select_row("work")
        await settle()

        assert view_model.selected_browser_option == "chrome/Profile 2" and view_model.can_open_browser
        view_model.open_browser()
        assert opened.actions.named("open_browser") == [(PROFILE_2,)]

    run(scenario)


def test_choosing_a_profile_drafts_the_whole_list_and_none_clears_it() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, SAVED)
        view_model = opened.view_model
        view_model.select_row("main")
        await settle()

        view_model.choose_browser_profile("chrome/Default")
        view_model.apply_draft()

        (draft,) = opened.actions.applied
        assert [(entry.account_id, entry.profile.folder) for entry in draft.browsers or ()] == [
            ("main", "Default"),
            ("work", "Profile 2"),
        ]
        view_model.select_row("work")
        view_model.choose_browser_profile("")
        assert view_model.selected_browser_option == ""
        view_model.apply_draft()
        # The first Apply's choice is still shown (its saved state has not arrived), so the list keeps it.
        assert [entry.account_id for entry in opened.actions.applied[1].browsers or ()] == ["main"]

    run(scenario)


def test_choosing_back_the_saved_profile_leaves_the_draft_empty() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, SAVED)
        view_model = opened.view_model
        view_model.select_row("work")
        await settle()

        view_model.choose_browser_profile("chrome/Default")
        assert view_model.can_apply
        view_model.choose_browser_profile("chrome/Profile 2")

        assert not view_model.can_apply

    run(scenario)


def test_a_chosen_profile_the_browser_does_not_list_stays_as_an_option_marked_not_found() -> None:
    async def scenario() -> None:
        gone = BrowserProfile(browser=BrowserKind.CHROME, folder="AgentsToolkit-work")
        opened = open_settings()
        show(opened, saved_config(browsers=(SubscriptionBrowser(account_id="work", profile=gone),)))
        opened.view_model.select_row("work")
        await settle()

        last = opened.view_model.browser_options[-1]
        assert (last.value, last.text) == (
            "chrome/AgentsToolkit-work",
            "Google Chrome · AgentsToolkit-work (not found)",
        )

    run(scenario)


def test_new_profile_is_made_in_the_first_browser_and_drafted_for_the_subscription() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        opened = open_settings(actions)
        show(opened)
        view_model = opened.view_model
        view_model.select_row("work")
        await settle()

        view_model.new_browser_profile()
        await settle()

        assert actions.named("create_browser_profile") == [(BrowserKind.CHROME, AgentKind.CLAUDE, "work")]
        assert view_model.selected_browser_option == "chrome/AgentsToolkit-work"
        assert len(actions.named("list_browsers")) == 2
        assert view_model.can_create_browser_profile

    run(scenario)


def test_a_new_profile_that_could_not_start_changes_nothing() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(new_profile=None)
        opened = open_settings(actions)
        show(opened)
        opened.view_model.select_row("work")
        await settle()

        opened.view_model.new_browser_profile()
        await settle()

        assert not opened.view_model.can_apply and opened.view_model.selected_browser_option == ""

    run(scenario)


def test_without_browsers_the_note_shows_and_a_new_profile_cannot_be_made() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(browsers=BrowserInventory()))
        show(opened)
        opened.view_model.select_row("work")
        await settle()

        assert opened.view_model.has_no_browsers and not opened.view_model.can_create_browser_profile
        opened.view_model.new_browser_profile()
        await settle()
        assert opened.actions.named("create_browser_profile") == []

    run(scenario)


def test_a_servers_subscription_has_no_browser_section() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, SERVER_TILE))
        opened.view_model.choose_subscriptions_machine("build-server")
        opened.view_model.select_row("build-server/main")
        await settle()

        assert not opened.view_model.show_browser and not opened.view_model.has_no_browsers

    run(scenario)


def test_the_help_follows_the_selected_subscription_s_agent() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, CODEX), installed=(AgentKind.CLAUDE, AgentKind.CODEX), signed_in=(AgentKind.CODEX,))
        view_model = opened.view_model
        view_model.choose_agent_type(AgentKind.CODEX)
        view_model.select_row("codex")
        await settle()

        assert view_model.browser_help.startswith("The tray only opens this profile.")
        assert [option.text for option in view_model.browser_options][2] == "Google Chrome · Work (Profile 2)"

    run(scenario)


def test_the_browsers_are_read_again_after_the_settings_closed_and_opened_the_page() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        opened = open_settings(actions)
        show(opened)
        view_model = opened.view_model
        view_model.select_row("work")
        await settle()
        view_model.closed()
        view_model.select_row("work")
        await settle()

        assert len(actions.named("list_browsers")) == 2

    run(scenario)
