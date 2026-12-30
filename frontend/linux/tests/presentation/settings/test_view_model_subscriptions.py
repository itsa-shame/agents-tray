"""The agents page: the type select, the table, its toolbar and the subscription's sheet
(SettingsViewModel.Subscriptions.cs; docs/settings-sheets/PLAN.md)."""

from __future__ import annotations

from dataclasses import replace

from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.sheets.subscription_sheet import SubscriptionSheet
from agents_toolkit.protocol.models import AgentKind, DefaultChoice, SettingsDraft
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


def test_the_table_lists_the_shown_agent_s_subscriptions_with_their_plans() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, WORK, CODEX))
        view_model = opened.view_model

        assert [option.value for option in view_model.agent_type_options] == [AgentKind.CLAUDE, AgentKind.CODEX]
        assert view_model.selected_agent_type == AgentKind.CLAUDE
        assert [(row.id, row.plan, row.is_default) for row in view_model.rows] == [
            ("main", "Max 5x", True),
            ("work", "Pro", False),
        ]
        assert view_model.has_rows and view_model.add_tip == "Add Claude subscription"

        view_model.choose_agent_type(AgentKind.CODEX)
        assert [row.id for row in view_model.rows] == ["codex"]

    run(scenario)


def test_the_radio_drafts_the_default_subscription() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model

        view_model.choose_default("work")

        assert [row.is_default for row in view_model.rows] == [False, True]
        assert [row.is_selected for row in view_model.rows] == [False, True]
        view_model.apply_draft()
        assert opened.actions.applied == [SettingsDraft(default=DefaultChoice(id="work", agent=AgentKind.CLAUDE))]

    run(scenario)


def test_an_applied_default_stays_shown_until_the_saved_state_has_it() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model

        view_model.choose_default("work")
        view_model.apply_draft()
        await settle()
        # Saved, but the card's state still names the old default: the radio does not jump back to it.
        assert [row.is_default for row in view_model.rows] == [False, True]
        assert not view_model.can_apply

        show(opened, tiles=(replace(MAIN, is_default=False), replace(WORK, is_default=True)))
        assert [row.is_default for row in view_model.rows] == [False, True]
        # The state had it, so the draft is gone: a later change made elsewhere shows.
        show(opened, tiles=(MAIN, WORK))
        assert [row.is_default for row in view_model.rows] == [True, False]

    run(scenario)


def test_a_refused_apply_keeps_the_choice_drafted_and_apply_on() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        opened.actions.apply_saves = False

        view_model.choose_default("work")
        view_model.apply_draft()
        assert not view_model.can_apply
        await settle()

        assert [row.is_default for row in view_model.rows] == [False, True]
        assert view_model.can_apply

    run(scenario)


def test_the_toolbar_acts_on_the_selected_row() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert not view_model.can_remove_row and not view_model.can_edit_row

        view_model.select_row("main")
        assert view_model.can_edit_row and not view_model.can_remove_row
        view_model.select_row("work")
        assert view_model.can_remove_row
        view_model.remove_row()
        await settle()

        assert opened.actions.named("remove_account") == [(WORK,)]

    run(scenario)


def test_plus_opens_the_add_subscription_window_for_the_agent_and_the_machine_shown() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, CODEX), installed=(AgentKind.CLAUDE, AgentKind.CODEX))
        view_model = opened.view_model

        view_model.add_row()
        view_model.choose_agent_type(AgentKind.CODEX)
        view_model.add_row()

        assert opened.actions.named("open_add_subscription") == [(None, AgentKind.CLAUDE), (None, AgentKind.CODEX)]
        assert not view_model.has_sheet

    run(scenario)


def test_a_subscription_s_sheet_renames_it_and_keeps_a_refusal_open() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(rename_error="Too long")
        opened = open_settings(actions)
        show(opened)
        view_model = opened.view_model

        view_model.open_subscription("work")
        sheet = view_model.sheet
        assert isinstance(sheet, SubscriptionSheet)
        assert sheet.card_id == "subscription-sheet" and sheet.primary_id == "subscription-save"
        assert [row.is_selected for row in view_model.rows] == [False, True]
        sheet.name = " "
        assert not sheet.can_primary
        sheet.name = "Office"
        await sheet.save()
        assert sheet.error == "Too long" and view_model.sheet is sheet

        actions.rename_error = None
        await sheet.save()
        assert not view_model.has_sheet
        assert actions.named("rename_account") == [(None, "work", "Office"), (None, "work", "Office")]
        assert actions.named("set_shared_memory") == []

    run(scenario)


def test_escape_closes_the_open_sheet_first() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model

        assert not view_model.cancel_editing()
        view_model.edit_row()
        assert not view_model.has_sheet
        view_model.select_row("work")
        view_model.edit_row()
        assert view_model.has_sheet
        assert view_model.cancel_editing()
        assert not view_model.has_sheet

    run(scenario)


def test_on_this_computer_the_main_codex_tile_counts_as_signed_in_as_before() -> None:
    """This computer's rule is unchanged: its scan, or the main subscription's tile (a server's is its scan only:
    test_view_model_machines)."""

    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, CODEX), installed=(AgentKind.CLAUDE, AgentKind.CODEX), signed_in=(AgentKind.CLAUDE,))
        view_model = opened.view_model

        view_model.choose_agent_type(AgentKind.CODEX)

        assert view_model.add_tip == "Add Codex subscription"
        assert [row.id for row in view_model.rows] == ["codex"]

    run(scenario)


def test_a_codex_not_signed_in_says_so_and_plus_still_opens_the_window() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions()
        opened = open_settings(actions)
        show(opened, installed=(AgentKind.CLAUDE, AgentKind.CODEX))
        view_model = opened.view_model

        view_model.choose_agent_type(AgentKind.CODEX)
        assert view_model.empty_text == "Not signed in"
        assert view_model.add_tip == "Add Codex subscription"
        view_model.add_row()
        assert actions.named("open_add_subscription") == [(None, AgentKind.CODEX)]
        assert actions.named("sign_in") == []

    run(scenario)


def test_a_search_hit_under_another_agent_type_shows_that_type() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, WORK, CODEX))
        view_model = opened.view_model
        view_model.select_page(SettingsPageId.SUBSCRIPTIONS)

        view_model.query = "codex main"

        assert view_model.selected_agent_type == AgentKind.CODEX
        assert [row.is_match for row in view_model.rows] == [True]

    run(scenario)
