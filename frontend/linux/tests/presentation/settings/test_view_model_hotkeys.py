"""The keymap page: recording, problems, the filter and "find by shortcut" (SettingsViewModel.Hotkeys.cs)."""

from __future__ import annotations

from agents_toolkit.domain import hotkeys
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.settings.models import ShortcutGroup
from agents_toolkit.presentation.settings.page_ids import TerminalSetting
from agents_toolkit.protocol.models import HotkeyAction, HotkeyModifiers, Hotkeys
from presentation.settings.settings_fakes import Opened, open_settings, run, saved_config, settle, show

CTRL_ALT = HotkeyModifiers.CTRL | HotkeyModifiers.ALT
SAVED = hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.TOGGLE_CARD, hotkeys.parse("Win+Alt+A"))


def opened_with_shortcuts() -> Opened:
    opened = open_settings(terminal=TerminalSetting.WINDOWS_TERMINAL, show_hotkeys=True)
    show(opened, saved_config(hotkeys=SAVED))
    return opened


def drafted(opened: Opened) -> Hotkeys:
    opened.view_model.apply_draft()
    draft = opened.actions.applied[-1]
    assert draft.hotkeys is not None
    return draft.hotkeys


def test_the_actions_sit_in_folders_with_their_keys() -> None:
    async def scenario() -> None:
        view_model = opened_with_shortcuts().view_model

        assert [(row.is_group, row.title, row.keys) for row in view_model.shortcut_rows] == [
            (True, "Card", ""),
            (False, view_model.t.hotkey_toggle_card, "Win+Alt+A"),
            (False, view_model.t.hotkey_history, "Not set"),
            (True, "Agents", ""),
            (False, view_model.t.new_agent, "Not set"),
        ]
        assert [row.show_keys for row in view_model.shortcut_rows if row.is_action] == [True, False, False]
        assert [row.show_not_set for row in view_model.shortcut_rows if row.is_action] == [False, True, True]

    run(scenario)


def test_folders_open_and_close() -> None:
    async def scenario() -> None:
        view_model = opened_with_shortcuts().view_model

        view_model.toggle_shortcut_group(ShortcutGroup.CARD)
        assert len(view_model.shortcut_rows) == 3
        view_model.collapse_all_shortcuts()
        assert [row.is_expanded for row in view_model.shortcut_rows] == [False, False]
        view_model.expand_all_shortcuts()
        assert len(view_model.shortcut_rows) == 5

    run(scenario)


def test_a_recorded_shortcut_is_drafted() -> None:
    async def scenario() -> None:
        opened = opened_with_shortcuts()
        view_model = opened.view_model

        view_model.record(HotkeyAction.HISTORY)
        row = next(row for row in view_model.shortcut_rows if row.action == HotkeyAction.HISTORY)
        assert row.is_recording and row.keys == "Press keys…" and row.is_selected
        assert view_model.can_edit_shortcut and not view_model.can_remove_shortcut

        opened.actions.press(KeyChord(modifiers=CTRL_ALT, key="h"))
        await settle()

        row = next(row for row in view_model.shortcut_rows if row.action == HotkeyAction.HISTORY)
        assert row.keys == "Ctrl+Alt+H" and not row.is_recording
        assert view_model.can_remove_shortcut
        assert hotkeys.hotkey_for(drafted(opened), HotkeyAction.HISTORY) == hotkeys.parse("Ctrl+Alt+H")

    run(scenario)


def test_a_chord_without_a_modifier_or_used_elsewhere_is_refused_with_a_reason() -> None:
    async def scenario() -> None:
        opened = opened_with_shortcuts()
        view_model = opened.view_model

        view_model.record(HotkeyAction.HISTORY)
        opened.actions.press(KeyChord(modifiers=HotkeyModifiers.SHIFT, key="h"))
        await settle()
        row = next(row for row in view_model.shortcut_rows if row.action == HotkeyAction.HISTORY)
        assert row.has_problem and row.problem == view_model.t.hotkey_needs_modifier

        view_model.select_shortcut(HotkeyAction.HISTORY)
        view_model.edit_shortcut()
        opened.actions.press(KeyChord(modifiers=HotkeyModifiers.WIN | HotkeyModifiers.ALT, key="a"))
        await settle()
        row = next(row for row in view_model.shortcut_rows if row.action == HotkeyAction.HISTORY)
        assert row.problem == f"Already used for “{view_model.t.hotkey_toggle_card}”"
        assert not view_model.can_apply

    run(scenario)


def test_recording_the_action_again_cancels_the_recording() -> None:
    async def scenario() -> None:
        opened = opened_with_shortcuts()
        view_model = opened.view_model

        view_model.record(HotkeyAction.NEW_AGENT)
        view_model.record(HotkeyAction.NEW_AGENT)
        await settle()

        assert not opened.actions.recording
        assert not any(row.is_recording for row in view_model.shortcut_rows)
        assert opened.actions.named("cancel_hotkey_recording") == [()]

    run(scenario)


def test_a_saved_shortcut_another_app_holds_is_marked() -> None:
    async def scenario() -> None:
        view_model = opened_with_shortcuts().view_model

        view_model.set_taken([HotkeyAction.TOGGLE_CARD])

        row = next(row for row in view_model.shortcut_rows if row.action == HotkeyAction.TOGGLE_CARD)
        assert row.problem == "Another app uses this shortcut"

    run(scenario)


def test_the_selected_shortcut_is_removed_into_the_draft() -> None:
    async def scenario() -> None:
        opened = opened_with_shortcuts()

        opened.view_model.select_shortcut(HotkeyAction.TOGGLE_CARD)
        opened.view_model.remove_shortcut()

        assert hotkeys.hotkey_for(drafted(opened), HotkeyAction.TOGGLE_CARD) is None

    run(scenario)


def test_the_filter_keeps_actions_by_name_or_keys_and_opens_their_folders() -> None:
    async def scenario() -> None:
        view_model = opened_with_shortcuts().view_model
        view_model.collapse_all_shortcuts()

        view_model.shortcut_filter = "win+alt"
        assert [row.action for row in view_model.shortcut_rows] == [None, HotkeyAction.TOGGLE_CARD]

        view_model.shortcut_filter = "agent"
        assert [row.action for row in view_model.shortcut_rows] == [None, HotkeyAction.NEW_AGENT]
        assert view_model.shortcut_rows[1].is_match

        view_model.shortcut_filter = "xyzzy"
        assert view_model.has_no_shortcut_rows

    run(scenario)


def test_find_by_shortcut_keeps_the_action_with_exactly_those_keys() -> None:
    async def scenario() -> None:
        opened = opened_with_shortcuts()
        view_model = opened.view_model

        view_model.find_shortcut()
        assert view_model.is_finding_shortcut
        opened.actions.press(KeyChord(modifiers=HotkeyModifiers.WIN | HotkeyModifiers.ALT, key="a"))
        await settle()

        assert not view_model.is_finding_shortcut
        assert view_model.shortcut_filter == "Win+Alt+A"
        assert [row.action for row in view_model.shortcut_rows] == [None, HotkeyAction.TOGGLE_CARD]

    run(scenario)


def test_apply_and_closing_stop_a_recording() -> None:
    async def scenario() -> None:
        opened = opened_with_shortcuts()
        view_model = opened.view_model

        view_model.record(HotkeyAction.HISTORY)
        view_model.apply_draft()
        await settle()
        assert not opened.actions.recording

        view_model.find_shortcut()
        view_model.closed()
        await settle()
        assert not view_model.is_finding_shortcut
        assert opened.actions.applied == []
        assert opened.actions.named("cancel_hotkey_recording") == [(), ()]

    run(scenario)


def test_linux_keeps_the_keymap_state_without_its_page() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, saved_config(hotkeys=SAVED))

        assert not opened.view_model.is_shortcuts_page
        assert len(opened.view_model.shortcut_rows) == 5
        opened.view_model.remove_shortcut()
        opened.view_model.apply_draft()
        assert opened.actions.applied == []

    run(scenario)
