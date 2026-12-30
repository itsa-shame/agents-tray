"""The launch configurations page (SettingsViewModel.Configurations.cs)."""

from __future__ import annotations

from agents_toolkit.domain import launch
from agents_toolkit.presentation.settings import configurations_page as configurations_page_rows
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.vm_configurations import EMPTY_OPTION, OTHER_OPTION
from agents_toolkit.protocol.models import AgentKind, AgentLaunchConfigs, LaunchArgument
from presentation.settings.settings_fakes import MAIN, WORK, Opened, open_settings, run, saved_config, show


def configurations_page() -> Opened:
    opened = open_settings()
    show(opened, saved_config(launch_configs=launch.LAUNCH_CONFIGS_NONE))
    opened.view_model.select_page(SettingsPageId.CONFIGURATIONS)
    return opened


def drafted(opened: Opened) -> AgentLaunchConfigs:
    opened.view_model.apply_draft()
    draft = opened.actions.applied[-1]
    assert draft.launch is not None
    return launch.configs_for(draft.launch, AgentKind.CLAUDE)


def test_the_saved_presets_are_listed_after_no_configuration() -> None:
    async def scenario() -> None:
        opened = open_settings()
        show(opened)
        view_model = opened.view_model

        assert view_model.selected_launch_agent == AgentKind.CLAUDE
        assert view_model.config_rows[0].is_none and view_model.config_rows[0].key == "none"
        assert view_model.config_rows[0].is_default and view_model.config_rows[0].is_selected
        assert view_model.config_rows[1].name == "Plan"
        assert view_model.config_rows[1].arguments == "--permission-mode plan"
        assert not view_model.has_config_editor
        assert [option.value for option in view_model.launch_agent_options] == [AgentKind.CLAUDE]

    run(scenario)


def test_a_new_empty_configuration_is_selected_and_edited() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        assert view_model.new_config_options[0].value == EMPTY_OPTION

        view_model.add_config_from(EMPTY_OPTION)

        assert view_model.has_config_editor
        assert view_model.config_name == "Configuration 1"
        assert view_model.config_preview == "Starts: claude"
        assert [row.name for row in view_model.config_rows] == ["No configuration", "Configuration 1"]
        assert drafted(opened).items[0].id == "configuration-1"

    run(scenario)


def test_a_preset_is_copied_under_a_unique_name() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model

        view_model.add_config_from("plan")
        view_model.add_config_from("plan")
        view_model.copy_config()

        assert [row.name for row in view_model.config_rows][1:] == ["Plan", "Plan (2)", "Plan (2) (3)"]
        assert [item.id for item in drafted(opened).items] == ["plan", "plan-2", "plan-2-3"]

    run(scenario)


def test_typing_the_name_drafts_it_without_rebuilding_the_editors() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        view_model.add_config_from("opus-max")
        rows = view_model.flag_rows

        view_model.config_name = "Opus"

        assert view_model.flag_rows is rows
        assert view_model.config_rows[1].name == "Opus"
        assert drafted(opened).items[0].name == "Opus"

    run(scenario)


def test_flags_are_added_edited_moved_and_removed() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        view_model.add_config_from(EMPTY_OPTION)
        assert "--model" in [option.value for option in view_model.flag_options]

        view_model.add_flag("--model")
        model = view_model.flag_rows[0]
        assert model.is_text and model.is_selected and view_model.can_remove_flag
        assert view_model.config_problems == "--model needs a value."
        assert "--model" not in [option.value for option in view_model.flag_options]
        model.value = "opus"
        assert not view_model.has_config_problems
        view_model.add_flag(OTHER_OPTION)
        view_model.flag_rows[1].flag = " --verbose "
        view_model.move_flag_up()
        assert view_model.config_preview == "Starts: claude --verbose --model opus"
        view_model.move_flag_up()

        view_model.flag_rows[1].select()
        view_model.remove_flag()
        assert drafted(opened).items[0].arguments == (LaunchArgument(flag="--verbose", value=None),)

    run(scenario)


def test_variables_are_added_and_removed() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        view_model.add_config_from(EMPTY_OPTION)

        view_model.add_variable("ANTHROPIC_MODEL")
        view_model.env_rows[0].value = "opus"
        view_model.add_variable(OTHER_OPTION)
        assert [(row.is_known, row.name) for row in view_model.env_rows] == [(True, "ANTHROPIC_MODEL"), (False, "")]
        assert "ANTHROPIC_MODEL" not in [option.value for option in view_model.env_options]
        assert view_model.can_remove_variable and view_model.has_config_problems
        view_model.remove_variable()

        assert [(item.name, item.value) for item in drafted(opened).items[0].environment] == [
            ("ANTHROPIC_MODEL", "opus")
        ]

    run(scenario)


def test_the_radio_drafts_the_configuration_new_agent_uses_and_removing_it_clears_it() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        view_model.add_config_from("plan")

        view_model.choose_config("plan")
        assert [row.is_default for row in view_model.config_rows] == [False, True]
        view_model.select_config(None)
        assert not view_model.has_config_editor
        view_model.select_config("plan")
        view_model.remove_config()

        assert [row.name for row in view_model.config_rows] == ["No configuration"]
        assert drafted(opened) == launch.AGENT_CONFIGS_NONE

    run(scenario)


def test_each_subscription_starts_with_the_agent_s_default_or_its_own_choice() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        view_model.add_config_from("plan")
        assert [option.value for option in view_model.config_scope_options] == ["", MAIN.id, WORK.id]
        assert view_model.selected_config_scope == configurations_page_rows.ALL_SCOPE

        view_model.choose_config_scope("work")
        assert [row.name for row in view_model.config_rows] == ["Agent default (none)", "No configuration", "Plan"]
        assert [row.key for row in view_model.config_rows if row.is_default] == ["inherit"]
        assert view_model.config_choice_column == "Chosen"

        view_model.choose_config("plan")
        assert [row.key for row in view_model.config_rows if row.is_default] == ["plan"]
        view_model.choose_config_scope("main")
        view_model.choose_config(None)
        assert [row.key for row in view_model.config_rows if row.is_default] == ["none"]
        assert dict(drafted(opened).subscriptions) == {"work": "plan", "main": ""}

        view_model.choose_config("\u0001inherit")
        assert dict(drafted(opened).subscriptions) == {"work": "plan"}
        assert drafted(opened).default_id is None

        # Closed and opened again, the page sets the agent's default, not the subscription picked last time.
        view_model.closed()
        assert view_model.selected_config_scope == configurations_page_rows.ALL_SCOPE

    run(scenario)


def test_the_tray_s_own_variables_are_shown_read_only() -> None:
    async def scenario() -> None:
        view_model = configurations_page().view_model

        assert [row.name for row in view_model.tray_variable_rows] == [
            "CLAUDE_CONFIG_DIR",
            "CLAUDE_CODE_ENABLE_CFC",
            "AGENTS_TOOLKIT_ACCOUNT",
        ]
        assert all(row.tag for row in view_model.tray_variable_rows)

        view_model.choose_launch_agent(AgentKind.CODEX)
        assert view_model.selected_launch_agent == AgentKind.CLAUDE

    run(scenario)


def test_an_echo_of_the_name_while_the_editors_fill_is_not_an_edit() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model
        view_model.add_config_from("plan")
        view_model.add_config_from("auto")
        echoes: list[str] = []

        def echo() -> None:
            echoes.append(view_model.config_name)
            view_model.config_name = ""

        view_model.watch("config_name", echo)
        view_model.select_config("plan")

        assert echoes == ["Plan"]
        assert view_model.config_name == "Plan"
        assert [row.name for row in view_model.config_rows][1:] == ["Plan", "Auto"]

    run(scenario)


def test_the_agent_s_telemetry_is_ticked_off_until_one_is_left_on() -> None:
    async def scenario() -> None:
        opened = configurations_page()
        view_model = opened.view_model

        assert [(row.id, row.setting, row.is_off) for row in view_model.telemetry_rows] == [
            ("claude-telemetry", "DISABLE_TELEMETRY=1", True),
            ("claude-error-reports", "DISABLE_ERROR_REPORTING=1", True),
        ]
        assert view_model.telemetry_rows[1].label == "Error reports"
        assert view_model.has_telemetry_rows and not view_model.has_telemetry_note

        view_model.toggle_telemetry("claude-error-reports")

        assert [row.is_off for row in view_model.telemetry_rows] == [True, False]
        view_model.apply_draft()
        assert opened.actions.applied[-1].telemetry == ("claude-error-reports",)

    run(scenario)
