"""AgentActions' browsers over a scripted backend (the Windows client's AgentActions.Browsers.cs; docs/chrome-profiles):
the list (empty when it fails), a profile opened or made (a failure told), the Add subscription window's choice saved
for the subscription found by its name."""

from __future__ import annotations

import asyncio
import dataclasses

from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import obj, to_json
from agents_toolkit.protocol.models import (
    Account,
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    InstalledBrowser,
    Language,
    LaunchOutcomeFailed,
    LaunchOutcomeStarted,
    NewBrowserProfile,
    SettingsDraft,
    SubscriptionBrowser,
)
from presentation.shell.fakes import NOW, WORK, make_accounts, make_config, make_shell, raises, returns, settle

T = texts_for(Language.EN)
PROFILE = BrowserProfile(browser=BrowserKind.CHROME, folder="Profile 2")
OTHER = BrowserProfile(browser=BrowserKind.EDGE, folder="Default")


def test_the_browsers_are_listed_and_a_failed_listing_is_none_found() -> None:
    async def scenario() -> None:
        shell = make_shell()
        found = BrowserInventory(browsers=(InstalledBrowser(browser=BrowserKind.EDGE, profiles=()),))
        shell.backend.answers[api.BROWSERS_LIST] = returns(found)
        assert await shell.actions.list_browsers() == found

        shell.backend.answers[api.BROWSERS_LIST] = raises("no answer")
        assert await shell.actions.list_browsers() == BrowserInventory()
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_open_browser_asks_for_the_profile_and_tells_a_failure() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.actions.open_browser(PROFILE)
        await settle()
        assert shell.backend.calls == [(api.BROWSERS_OPEN, {"profile": to_json(obj(BrowserProfile), PROFILE)})]
        assert shell.dialogs.alerts == []

        shell.backend.answers[api.BROWSERS_OPEN] = returns(LaunchOutcomeFailed(error="chrome is not installed"))
        shell.actions.open_browser(PROFILE)
        await settle()
        assert shell.dialogs.told() == [(T.action_error, "chrome is not installed")]

    asyncio.run(scenario())


def test_a_new_profile_is_returned_and_one_that_did_not_start_is_told() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.BROWSERS_CREATE] = returns(
            NewBrowserProfile(profile=PROFILE, outcome=LaunchOutcomeStarted())
        )
        assert await shell.actions.create_browser_profile(BrowserKind.CHROME, AgentKind.CLAUDE, "work") == PROFILE
        assert shell.backend.calls == [
            (api.BROWSERS_CREATE, {"browser": "chrome", "agent": "claude", "accountId": "work"})
        ]

        shell.backend.answers[api.BROWSERS_CREATE] = returns(
            NewBrowserProfile(outcome=LaunchOutcomeFailed(error="could not start"))
        )
        assert await shell.actions.create_browser_profile(BrowserKind.EDGE, AgentKind.CLAUDE, "work") is None
        assert shell.dialogs.told() == [(T.action_error, "could not start")]

        shell.backend.answers[api.BROWSERS_CREATE] = raises("backend gone")
        assert await shell.actions.create_browser_profile(BrowserKind.EDGE, AgentKind.CLAUDE, "work") is None
        assert shell.dialogs.told()[-1] == (T.action_error, "backend gone")

    asyncio.run(scenario())


def test_the_profile_of_a_subscription_just_added_is_saved_with_the_others_by_the_name_it_was_given() -> None:
    async def scenario() -> None:
        config = dataclasses.replace(make_config(), browsers=(SubscriptionBrowser(account_id="main", profile=OTHER),))
        shell = make_shell(config)

        shell.actions.set_browser_profile(AgentKind.CLAUDE, "work", PROFILE)
        await settle()

        expected = SettingsDraft(
            browsers=(
                SubscriptionBrowser(account_id="main", profile=OTHER),
                SubscriptionBrowser(account_id=WORK.id, profile=PROFILE),
            )
        )
        assert shell.backend.calls == [(api.SETTINGS_APPLY, {"draft": to_json(obj(SettingsDraft), expected)})]

    asyncio.run(scenario())


def test_a_subscription_that_is_not_listed_or_is_a_servers_gets_no_profile() -> None:
    async def scenario() -> None:
        server = Account(
            id="work", name="Server", is_main=False, created_at=NOW, agent=AgentKind.CLAUDE, machine_id="build-server"
        )
        state = make_accounts()
        shell = make_shell(accounts_state=dataclasses.replace(state, accounts=(server,)))

        shell.actions.set_browser_profile(AgentKind.CLAUDE, "Server", PROFILE)
        shell.actions.set_browser_profile(AgentKind.CLAUDE, "Nobody", PROFILE)
        await settle()

        assert shell.backend.calls == []

    asyncio.run(scenario())
