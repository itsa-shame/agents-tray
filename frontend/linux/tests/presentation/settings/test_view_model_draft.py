"""OK / Apply / Cancel over the draft, and the language, folder and terminal pages (SettingsViewModel.cs, .Draft.cs)."""

from __future__ import annotations

from agents_toolkit.presentation.settings.page_ids import TerminalSetting
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import FolderPin, Language, SettingsDraft, TerminalAppChoice, TerminalTarget
from presentation.settings.settings_fakes import FakeSettingsActions, open_settings, run, saved_config, settle, show

SITE = "/home/user/projects/site"


def test_a_choice_is_drafted_until_apply_saves_it() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert [option.text for option in view_model.language_options] == ["English", "Русский"]

        view_model.choose_language(Language.RU)
        assert view_model.selected_language == Language.RU
        assert view_model.can_apply
        assert opened.actions.applied == []

        view_model.apply_draft()
        assert opened.actions.applied == [SettingsDraft(language=Language.RU)]
        assert not view_model.can_apply
        assert opened.closes == []

    run(scenario)


def test_a_choice_back_to_the_saved_value_leaves_the_draft() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)

        opened.view_model.new_tab()
        assert opened.view_model.terminal_new_tab and opened.view_model.can_apply
        opened.view_model.new_window()

        assert opened.view_model.terminal_new_window
        assert not opened.view_model.can_apply

    run(scenario)


def test_ok_saves_and_closes_cancel_only_closes() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)

        opened.view_model.choose_language(Language.RU)
        opened.view_model.close()
        assert opened.closes == [None]
        assert opened.actions.applied == []
        opened.view_model.closed()
        assert opened.view_model.selected_language == Language.EN
        assert not opened.view_model.can_apply

        opened.view_model.new_tab()
        opened.view_model.ok()
        assert opened.actions.applied == [SettingsDraft(terminal=TerminalTarget.NEW_TAB)]
        assert opened.closes == [None, None]

    run(scenario)


def test_nothing_drafted_saves_nothing() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)

        opened.view_model.apply_draft()

        assert opened.actions.applied == []

    run(scenario)


def test_the_folder_page_pins_a_folder_or_follows_the_last_one() -> None:
    async def scenario() -> None:
        opened = open_settings(FakeSettingsActions(folder=SITE))
        show(opened, saved_config(last_folder="/home/user/projects/shop"))
        view_model = opened.view_model
        assert view_model.folder_last_used and not view_model.folder_pinned
        assert view_model.last_folder_text == "/home/user/projects/shop"
        assert view_model.pinned_folder_text == "/home/user/projects/shop"

        view_model.pin_folder()
        assert view_model.folder_pinned
        view_model.use_last_folder()
        assert view_model.folder_last_used and not view_model.can_apply

        view_model.choose_folder()
        await settle()
        assert view_model.pinned_folder_text == SITE
        view_model.apply_draft()
        assert opened.actions.applied == [SettingsDraft(folder=FolderPin(folder=SITE))]

    run(scenario)


def test_the_terminal_emulator_is_drafted_as_typed_and_its_hint_asks_the_backend_once() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model

        assert view_model.terminal_app_hint == ""
        assert view_model.terminal_app_hint == ""
        await settle()
        assert view_model.terminal_app_hint == "Automatic: kitty"
        assert len(opened.actions.named("automatic_terminal")) == 1

        view_model.terminal_app_text = "  foot "
        assert view_model.terminal_app_text == "  foot "
        view_model.apply_draft()
        assert opened.actions.applied == [SettingsDraft(terminal_app=TerminalAppChoice(app="foot"))]

    run(scenario)


def test_the_saved_terminal_emulator_fills_the_field() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, saved_config(terminal_app="alacritty"))

        assert opened.view_model.terminal_app_text == "alacritty"

    run(scenario)


def test_without_an_emulator_page_there_is_no_hint() -> None:
    async def scenario() -> None:
        opened = open_settings(terminal=TerminalSetting.NONE)
        show(opened)

        assert opened.view_model.terminal_app_hint == ""
        await settle()
        assert opened.actions.named("automatic_terminal") == []

    run(scenario)


def test_the_texts_follow_the_saved_language_and_the_data_folder_opens() -> None:
    async def scenario() -> None:
        opened = open_settings()
        heard: list[str] = []
        opened.view_model.watch("t", lambda: heard.append("t"))

        show(opened, saved_config(language=Language.RU))
        opened.view_model.open_data_folder()

        assert opened.view_model.t is texts_for(Language.RU)
        assert heard == ["t"]
        assert opened.view_model.data_folder.endswith("AgentsToolkit")
        assert opened.actions.named("open_data_folder") == [()]

    run(scenario)
