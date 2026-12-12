"""The agents page: the type select, the table, its toolbar and forms (SettingsViewModel.Subscriptions.cs)."""

from __future__ import annotations

from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.protocol.models import AgentKind, DefaultChoice, SeedItem, SettingsDraft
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

CONFIG_SEED = SeedItem(key="codex-config", relative_path="config.toml", is_folder=False)
SKILLS_SEED = SeedItem(key="codex-skills", relative_path="skills", is_folder=True)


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


def test_the_toolbar_acts_on_the_selected_row() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model
        assert not view_model.can_remove_row and not view_model.can_rename_row

        view_model.select_row("main")
        assert view_model.can_rename_row and not view_model.can_remove_row
        view_model.select_row("work")
        assert view_model.can_remove_row
        view_model.remove_row()
        await settle()

        assert opened.actions.named("remove_account") == [(WORK,)]

    run(scenario)


def test_a_new_claude_subscription_is_added_in_the_form_under_the_table() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(add_error="That name is taken")
        opened = open_settings(actions)
        show(opened)
        view_model = opened.view_model

        view_model.add_row()
        assert view_model.show_add_form and not view_model.can_add_row
        view_model.add.name = "Team"
        view_model.add.token = "sk-ant-token"
        view_model.add.get_token()
        view_model.add.confirm()
        assert view_model.add.busy and not view_model.add.can_confirm
        await settle()
        assert view_model.add.error == "That name is taken" and view_model.show_add_form
        assert not view_model.add.busy

        actions.add_error = None
        view_model.add.confirm()
        await settle()
        assert not view_model.show_add_form
        assert view_model.add.token == ""
        assert actions.named("add_account") == [(None, "Team", "sk-ant-token"), (None, "Team", "sk-ant-token")]
        assert actions.named("open_setup_token") == [(None,)]

    run(scenario)


def test_a_rename_happens_in_the_row_and_closes_once_saved() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(rename_error="Too long")
        opened = open_settings(actions)
        show(opened)
        view_model = opened.view_model

        view_model.start_rename("work")
        editing = view_model.rows[1]
        assert editing.is_editing and not editing.is_shown and editing.editor is not None
        assert view_model.rows[0].editor is None
        editing.editor.name = "Office"
        editing.editor.save()
        await settle()
        assert editing.editor.error == "Too long" and editing.editor.has_error

        actions.rename_error = None
        editing.editor.save()
        await settle()
        assert not view_model.rows[1].is_editing
        assert actions.named("rename_account") == [(None, "work", "Office"), (None, "work", "Office")]

    run(scenario)


def test_escape_closes_an_open_form_first() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model

        assert not view_model.cancel_editing()
        view_model.rename_row()
        view_model.select_row("work")
        view_model.rename_row()
        assert view_model.rows[1].is_editing
        assert view_model.cancel_editing()
        assert not view_model.rows[1].is_editing

    run(scenario)


def test_on_this_computer_the_main_codex_tile_counts_as_signed_in_as_before() -> None:
    """This computer's rule is unchanged: its scan, or the main subscription's tile (a server's is its scan only:
    test_view_model_machines)."""

    async def scenario() -> None:
        actions = FakeSettingsActions(seeds=(CONFIG_SEED, SKILLS_SEED))
        opened = open_settings(actions)
        show(opened, tiles=(MAIN, CODEX), installed=(AgentKind.CLAUDE, AgentKind.CODEX), signed_in=(AgentKind.CLAUDE,))
        view_model = opened.view_model

        view_model.choose_agent_type(AgentKind.CODEX)

        assert view_model.add_tip == "Add Codex subscription"

    run(scenario)


def test_codex_signs_in_first_then_adds_subscriptions_in_folders() -> None:
    async def scenario() -> None:
        actions = FakeSettingsActions(seeds=(CONFIG_SEED, SKILLS_SEED))
        opened = open_settings(actions)
        show(opened, installed=(AgentKind.CLAUDE, AgentKind.CODEX))
        view_model = opened.view_model

        view_model.choose_agent_type(AgentKind.CODEX)
        assert view_model.empty_text == "Not signed in"
        assert view_model.add_tip == "Sign in"
        view_model.add_row()
        assert actions.named("sign_in") == [(None, AgentKind.CODEX)]

        show(opened, tiles=(MAIN, CODEX), installed=(AgentKind.CLAUDE, AgentKind.CODEX), signed_in=(AgentKind.CODEX,))
        assert view_model.add_tip == "Add Codex subscription"
        view_model.add_row()
        await settle()
        form = view_model.add_folder
        assert view_model.show_folder_add_form and not view_model.can_add_row
        assert [choice.text for choice in form.choices] == [
            "Settings (config.toml): model, MCP servers, trusted projects",
            "Skills (skills)",
        ]
        assert [choice.is_checked for choice in form.choices] == [True, True]
        assert form.title != "" and not form.has_warning
        form.choices[1].toggle()
        form.name = "Work"
        form.confirm()
        await settle()

        assert actions.named("add_folder_account") == [(None, AgentKind.CODEX, "Work", (CONFIG_SEED,))]
        assert not view_model.show_folder_add_form

    run(scenario)


def test_the_card_s_plus_opens_the_folder_form_on_the_agents_page() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened, tiles=(MAIN, CODEX), installed=(AgentKind.CLAUDE, AgentKind.CODEX))
        view_model = opened.view_model

        view_model.begin_add_folder(AgentKind.CODEX)
        await settle()

        assert view_model.is_subscriptions_page
        assert view_model.selected_agent_type == AgentKind.CODEX
        assert view_model.show_folder_add_form
        assert view_model.add_folder.has_no_choices
        view_model.add_folder.cancel()
        assert not view_model.show_folder_add_form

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
