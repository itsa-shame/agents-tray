"""AgentActions' settings, folders, dialogs and platform calls over a scripted backend
(UI/Common/Shell/AgentActions.cs). The MAUI client has no tests of AgentActions; these cover its behaviour."""

from __future__ import annotations

import asyncio
from collections.abc import Callable

import pytest

from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.shell.agent_actions import AgentActions
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol import api
from agents_toolkit.protocol._wire import obj, to_json
from agents_toolkit.protocol.models import (
    AccountError,
    AccountsChange,
    AgentKind,
    AutomationPermission,
    DefaultChoice,
    FolderPin,
    HistoryFolders,
    Hotkey,
    HotkeyAction,
    HotkeyModifiers,
    Language,
    LaunchRequest,
    RecentSession,
    ScriptFailure,
    SettingsDraft,
    TerminalTarget,
    TileColor,
    TileLook,
    TileMode,
)
from presentation.shell.fakes import (
    CARD,
    HOME,
    SETTINGS,
    TEAM,
    WORK,
    Params,
    make_accounts,
    make_config,
    make_shell,
    raises,
    recent_row,
    returns,
    settle,
    tile,
)

T = texts_for(Language.EN)
LOOK = TileLook(hidden=True, color=TileColor.RED)
HOTKEY = Hotkey(modifiers=HotkeyModifiers.CTRL | HotkeyModifiers.ALT, key="A")
FOLDERS = HistoryFolders(pinned=(HOME + "/site",), hidden=())

type Change = Callable[[AgentActions], None]

CHANGES: list[tuple[Change, str, Params]] = [
    (lambda a: a.set_language(Language.RU), api.SETTINGS_SET_LANGUAGE, {"language": "ru"}),
    (lambda a: a.set_terminal(TerminalTarget.NEW_TAB), api.SETTINGS_SET_TERMINAL, {"terminal": "newTab"}),
    (
        lambda a: a.set_hotkey(HotkeyAction.TOGGLE_CARD, HOTKEY),
        api.SETTINGS_SET_HOTKEY,
        {"action": "toggleCard", "hotkey": to_json(obj(Hotkey), HOTKEY)},
    ),
    (lambda a: a.set_hotkey(HotkeyAction.HISTORY, None), api.SETTINGS_SET_HOTKEY, {"action": "history"}),
    (
        lambda a: a.set_tile_look(None, WORK.id, LOOK),
        api.SETTINGS_SET_TILE_LOOK,
        {"id": WORK.id, "look": to_json(obj(TileLook), LOOK)},
    ),
    (lambda a: a.show_all_tiles(), api.SETTINGS_SHOW_ALL_TILES, {}),
    (lambda a: a.set_subscription_view(TileMode.LIST), api.SETTINGS_SET_SUBSCRIPTION_VIEW, {"view": "list"}),
    (
        lambda a: a.set_history_folders(FOLDERS),
        api.SETTINGS_SET_HISTORY_FOLDERS,
        {"folders": to_json(obj(HistoryFolders), FOLDERS)},
    ),
    (
        lambda a: a.toggle_pinned_session(recent_row(AgentKind.CODEX, TEAM.id)),
        api.SETTINGS_TOGGLE_PINNED_SESSION,
        {"session": to_json(obj(RecentSession), recent_row(AgentKind.CODEX, TEAM.id).to_session())},
    ),
    (lambda a: a.pin_folder(HOME + "/site"), api.SETTINGS_PIN_FOLDER, {"folder": HOME + "/site"}),
    (lambda a: a.pin_folder(None), api.SETTINGS_PIN_FOLDER, {}),
    (
        lambda a: a.set_subscription_config(AgentKind.CODEX, TEAM.id, "plan"),
        api.SETTINGS_SET_SUBSCRIPTION_CONFIG,
        {"agent": "codex", "accountId": TEAM.id, "choice": "plan"},
    ),
]


@pytest.mark.parametrize(("change", "method", "params"), CHANGES)
def test_a_setting_is_saved_at_once(change: Change, method: str, params: Params) -> None:
    async def scenario() -> None:
        shell = make_shell()
        change(shell.actions)
        await settle()

        assert shell.backend.calls == [(method, params)]
        assert shell.dialogs.alerts == []

    asyncio.run(scenario())


def test_a_setting_that_cannot_be_saved_is_told() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SETTINGS_SET_LANGUAGE] = raises("read-only settings")
        shell.actions.set_language(Language.RU)
        await settle()

        assert shell.dialogs.told() == [(T.action_error, "read-only settings")]

    asyncio.run(scenario())


# Apply, then set the default


def test_apply_saves_the_draft_then_makes_the_drafted_subscription_the_default() -> None:
    async def scenario() -> None:
        shell = make_shell()
        draft = SettingsDraft(language=Language.RU, default=DefaultChoice(id=TEAM.id, agent=AgentKind.CODEX))
        assert await shell.actions.apply_settings(draft)
        await settle()

        assert shell.backend.calls == [
            (api.SETTINGS_APPLY, {"draft": to_json(obj(SettingsDraft), draft)}),
            (api.SUBSCRIPTIONS_SET_DEFAULT, {"id": TEAM.id}),
        ]

    asyncio.run(scenario())


@pytest.mark.parametrize(
    "draft",
    [
        SettingsDraft(folder=FolderPin(folder=HOME + "/site")),
        SettingsDraft(default=DefaultChoice(id=WORK.id, agent=AgentKind.CLAUDE)),
    ],
)
def test_apply_leaves_the_default_alone_without_a_change_of_it(draft: SettingsDraft) -> None:
    async def scenario() -> None:
        shell = make_shell(accounts_state=make_accounts(default_id=WORK.id))
        await shell.actions.apply_settings(draft)
        await settle()

        assert shell.backend.methods() == [api.SETTINGS_APPLY]

    asyncio.run(scenario())


def test_apply_that_fails_tells_it_and_sets_no_default() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SETTINGS_APPLY] = raises("disk full")
        draft = SettingsDraft(default=DefaultChoice(id=WORK.id, agent=AgentKind.CLAUDE))
        assert not await shell.actions.apply_settings(draft)
        await settle()

        assert shell.backend.methods() == [api.SETTINGS_APPLY]
        assert shell.dialogs.told() == [(T.action_error, "disk full")]

    asyncio.run(scenario())


def test_a_refused_default_after_apply_is_told() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.SUBSCRIPTIONS_SET_DEFAULT] = returns(AccountsChange(error=AccountError.NOT_FOUND))
        draft = SettingsDraft(default=DefaultChoice(id=WORK.id, agent=AgentKind.CLAUDE))
        assert not await shell.actions.apply_settings(draft)
        await settle()

        assert shell.dialogs.told() == [(T.error_text(AccountError.NOT_FOUND), "")]

    asyncio.run(scenario())


def test_use_account_makes_its_agent_the_default_and_the_subscription_its_default() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.actions.use_account(tile(TEAM.id, AgentKind.CODEX))
        await settle()
        default = make_shell(accounts_state=make_accounts(default_id=WORK.id))
        default.actions.use_account(tile(WORK.id))
        await settle()

        assert sorted(shell.backend.calls, key=lambda call: call[0]) == [
            (api.SETTINGS_SET_DEFAULT_AGENT, {"agent": "codex"}),
            (api.SUBSCRIPTIONS_SET_DEFAULT, {"id": TEAM.id}),
        ]
        assert default.backend.calls == [(api.SETTINGS_SET_DEFAULT_AGENT, {"agent": "claude"})]

    asyncio.run(scenario())


# Folders


def test_pick_folder_asks_the_platform_over_the_picker_owner_while_the_card_is_held() -> None:
    async def scenario() -> None:
        shell = make_shell(make_config(pinned_folder=HOME + "/pinned"))
        shell.platform.pick_answer = HOME + "/picked"
        assert await shell.actions.pick_folder() == HOME + "/picked"

        assert shell.platform.picks == [(SETTINGS, HOME + "/pinned", True)]
        assert shell.host.holding == 0

    asyncio.run(scenario())


def test_pick_folder_without_a_window_to_own_the_picker_picks_nothing() -> None:
    async def scenario() -> None:
        shell = make_shell(picker_owner=None)
        shell.platform.pick_answer = HOME + "/picked"
        assert await shell.actions.pick_folder() is None

        assert shell.platform.picks == []
        assert shell.host.holds == 1

    asyncio.run(scenario())


def test_choosing_a_folder_starts_the_default_agent_or_the_tile_agent_there() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.platform.pick_answer = HOME + "/picked"
        await shell.actions.choose_folder()
        await shell.actions.choose_folder_for(tile(TEAM.id, AgentKind.CODEX))
        shell.platform.pick_answer = None
        await shell.actions.choose_folder()
        await settle()

        assert shell.backend.launched() == [
            LaunchRequest(folder=HOME + "/picked", account_id="main", agent=AgentKind.CLAUDE, sign_in=False),
            LaunchRequest(folder=HOME + "/picked", account_id=TEAM.id, agent=AgentKind.CODEX, sign_in=False),
        ]

    asyncio.run(scenario())


def test_choosing_the_pinned_folder_pins_the_picked_one() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.platform.pick_answer = HOME + "/picked"
        await shell.actions.choose_pinned_folder()
        shell.platform.pick_answer = None
        await shell.actions.choose_pinned_folder()
        await settle()

        assert shell.backend.calls == [(api.SETTINGS_PIN_FOLDER, {"folder": HOME + "/picked"})]

    asyncio.run(scenario())


# Dialogs and the platform


def test_info_alerts_over_the_dialog_owner_while_the_card_is_held() -> None:
    async def scenario() -> None:
        shell = make_shell()
        await shell.actions.info("Title")
        await shell.actions.info("Title", "Message")

        assert [
            (alert.owner, alert.title, alert.message, alert.cancel, alert.held) for alert in shell.dialogs.alerts
        ] == [
            (CARD, "Title", "", "OK", True),
            (CARD, "Title", "Message", "OK", True),
        ]
        assert shell.host.holding == 0

    asyncio.run(scenario())


@pytest.mark.parametrize(
    ("permission", "told"),
    [
        (AutomationPermission.DENIED, (T.terminal_not_allowed, T.terminal_not_allowed_text)),
        (AutomationPermission.NO_ANSWER, (T.terminal_no_answer, T.terminal_no_answer_text)),
        (AutomationPermission.FAILED, (T.launch_error, "osascript failed")),
    ],
)
def test_a_failed_terminal_script_is_told_by_its_permission(
    permission: AutomationPermission, told: tuple[str, str]
) -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.actions.tell_script_failure(ScriptFailure(permission=permission, error="osascript failed"))
        await settle()

        assert shell.dialogs.told() == [told]

    asyncio.run(scenario())


def test_the_automatic_terminal_is_empty_when_none_is_found() -> None:
    async def scenario() -> None:
        shell = make_shell()
        shell.backend.answers[api.LAUNCH_AUTOMATIC_TERMINAL] = returns("kitty")
        assert await shell.actions.automatic_terminal() == "kitty"
        shell.backend.answers[api.LAUNCH_AUTOMATIC_TERMINAL] = raises("no terminal")
        assert await shell.actions.automatic_terminal() == ""

    asyncio.run(scenario())


def test_hotkey_recording_is_the_platform_own() -> None:
    async def scenario() -> None:
        shell = make_shell()
        assert await shell.actions.record_hotkey() is None
        shell.platform.chord = KeyChord(modifiers=HotkeyModifiers.CTRL, key="K")
        assert await shell.actions.record_hotkey() == KeyChord(modifiers=HotkeyModifiers.CTRL, key="K")
        shell.actions.cancel_hotkey_recording()

        assert shell.platform.cancelled == 1

    asyncio.run(scenario())
