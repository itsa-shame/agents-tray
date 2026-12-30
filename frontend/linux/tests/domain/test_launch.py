"""Launch configurations, presets, rules and known flags (the Domain cases of
Core.Tests/Services/Launch/LaunchConfigTests.cs and LaunchPresetsTests.cs)."""

from __future__ import annotations

import dataclasses

import pytest

from agents_toolkit.domain import (
    agents,
    known_flags,
    launch,
    launch_names,
    launch_presets,
    launch_rules,
    tray_variables,
)
from agents_toolkit.domain.known_flags import FlagKind
from agents_toolkit.domain.launch_rules import LaunchProblem, LaunchProblemKind
from agents_toolkit.protocol.models import AgentKind, AgentLaunchConfigs, EnvVariable, LaunchArgument, LaunchConfig

PLAN = LaunchConfig(
    id="plan",
    name="Plan",
    arguments=(LaunchArgument(flag="--permission-mode", value="plan"), LaunchArgument(flag="--verbose", value=None)),
    environment=(EnvVariable(name="MAX_THINKING_TOKENS", value="8000"),),
)
SHORT_PLAN = LaunchConfig(
    id="plan", name="Plan", arguments=(LaunchArgument(flag="--permission-mode", value="plan"),), environment=()
)
REVIEW = LaunchConfig(
    id="review", name="Review", arguments=(LaunchArgument(flag="--effort", value="high"),), environment=()
)


def two(first: LaunchConfig, second: LaunchConfig) -> AgentLaunchConfigs:
    return launch.add(launch.add(launch.AGENT_CONFIGS_NONE, first), second)


# LaunchConfigTests


def test_ids_come_from_the_name_and_stay_unique() -> None:
    assert launch.new_id("Plan mode!", []) == "plan-mode"
    assert launch.new_id("plan  MODE", ["plan-mode"]) == "plan-mode-2"
    assert launch.new_id("Режим", []) == "config"
    assert launch.is_id("plan-mode-2")
    assert not launch.is_id("Plan")
    assert not launch.is_id("a;b")


def test_removing_the_default_leaves_none_and_an_unknown_default_is_ignored() -> None:
    yolo = dataclasses.replace(PLAN, id="yolo", name="Yolo")
    configs = launch.with_default(two(PLAN, yolo), "plan")

    assert launch.default_of(configs) == PLAN
    assert launch.remove(configs, "plan").default_id is None
    assert launch.with_default(configs, "missing").default_id is None
    assert configs == launch.with_default(two(PLAN, yolo), "plan")


def test_a_good_configuration_has_no_problems_and_becomes_arguments_and_variables() -> None:
    assert launch_rules.check(AgentKind.CLAUDE, PLAN, [PLAN]) == ()
    assert launch_rules.arguments(AgentKind.CLAUDE, PLAN) == ("--permission-mode", "plan", "--verbose")
    assert launch_rules.environment(PLAN)["MAX_THINKING_TOKENS"] == "8000"
    assert launch_rules.preview(AgentKind.CLAUDE, PLAN) == "claude --permission-mode plan --verbose"


def test_a_flag_with_an_optional_value_goes_alone_or_joined_with_equals() -> None:
    config = dataclasses.replace(
        PLAN,
        arguments=(
            LaunchArgument(flag="--remote-control", value=None),
            LaunchArgument(flag="--worktree", value="fix-login"),
            LaunchArgument(flag="--debug", value="hooks,mcp"),
        ),
    )

    assert launch_rules.check(AgentKind.CLAUDE, config, []) == ()
    assert launch_rules.arguments(AgentKind.CLAUDE, config) == (
        "--remote-control",
        "--worktree=fix-login",
        "--debug=hooks,mcp",
    )


@pytest.mark.parametrize(
    ("flag", "value", "kind"),
    [
        ("--permission-mode", "yolo", LaunchProblemKind.VALUE_NOT_A_CHOICE),
        ("--permission-mode", "", LaunchProblemKind.VALUE_MISSING),
        ("--verbose", "1", LaunchProblemKind.VALUE_NOT_TAKEN),
        ("--resume", "x", LaunchProblemKind.FLAG_RESERVED),
        ("--print", None, LaunchProblemKind.FLAG_RESERVED),
        ("model", "opus", LaunchProblemKind.FLAG_INVALID),
        ("--append-system-prompt", 'say "hi"', LaunchProblemKind.VALUE_UNSAFE),
        ("--add-dir", "a & calc", LaunchProblemKind.VALUE_UNSAFE),
        ("--add-dir", "line\nbreak", LaunchProblemKind.VALUE_UNSAFE),
    ],
)
def test_bad_flags_are_named(flag: str, value: str | None, kind: LaunchProblemKind) -> None:
    config = dataclasses.replace(PLAN, arguments=(LaunchArgument(flag=flag, value=value),), environment=())

    assert launch_rules.check(AgentKind.CLAUDE, config, []) == (LaunchProblem(kind=kind, index=0, subject=flag),)


def test_unknown_flags_pass_with_or_without_a_value_when_well_formed() -> None:
    config = dataclasses.replace(
        PLAN,
        arguments=(LaunchArgument(flag="--brief", value=None), LaunchArgument(flag="--name", value="work")),
        environment=(),
    )

    assert launch_rules.check(AgentKind.CLAUDE, config, []) == ()


@pytest.mark.parametrize(
    ("name", "kind"),
    [
        ("CODEX_HOME", LaunchProblemKind.VARIABLE_RESERVED),
        ("claude_code_oauth_token", LaunchProblemKind.VARIABLE_RESERVED),
        ("1BAD", LaunchProblemKind.VARIABLE_INVALID),
    ],
)
def test_bad_variables_are_named(name: str, kind: LaunchProblemKind) -> None:
    config = dataclasses.replace(PLAN, arguments=(), environment=(EnvVariable(name=name, value="x"),))

    assert launch_rules.check(AgentKind.CODEX, config, []) == (LaunchProblem(kind=kind, index=0, subject=name),)


def test_names_must_be_there_and_unique_per_agent() -> None:
    other = dataclasses.replace(PLAN, id="other", name=" plan ")

    (taken,) = launch_rules.check(AgentKind.CLAUDE, PLAN, [PLAN, other])
    assert taken.kind == LaunchProblemKind.NAME_TAKEN
    (empty,) = launch_rules.check(AgentKind.CLAUDE, dataclasses.replace(PLAN, name=" "), [])
    assert empty.kind == LaunchProblemKind.NAME_EMPTY


def test_known_flags_have_unique_names_and_reserved_flags_are_not_offered() -> None:
    for agent in agents.ALL:
        flags = known_flags.flags_for(agent)
        assert len(flags) == len({flag.flag for flag in flags})
        assert not any(known_flags.is_reserved_flag(agent, flag.flag) for flag in flags)
        assert all(flag.choices for flag in flags if flag.kind == FlagKind.CHOICE)

    assert known_flags.pascal("--permission-mode") == "PermissionMode"
    assert known_flags.pascal("MAX_THINKING_TOKENS") == "MaxThinkingTokens"


# LaunchPresetsTests


def test_every_preset_passes_the_checks_and_has_a_unique_id_and_name() -> None:
    for agent in agents.ALL:
        presets = launch_presets.presets_for(agent)
        assert presets
        assert all(launch_rules.check(agent, preset, presets) == () for preset in presets)
        assert len(presets) == len({preset.id for preset in presets})
        assert all(launch.is_id(preset.id) for preset in presets)

    assert all(launch.configs_for(launch_presets.all_presets(), agent).default_id is None for agent in agents.ALL)


def test_a_subscription_follows_the_agent_default_until_it_chooses_its_own_or_none() -> None:
    configs = launch.with_default(two(SHORT_PLAN, REVIEW), "plan")

    assert launch.for_subscription(configs, "work") == SHORT_PLAN
    assert launch.for_subscription(launch.with_subscription(configs, "work", "review"), "work") == REVIEW
    assert launch.for_subscription(launch.with_subscription(configs, "work", launch.NONE_CHOICE), "work") is None
    cleared = launch.with_subscription(launch.with_subscription(configs, "work", "review"), "work", None)
    assert launch.for_subscription(cleared, "work") == SHORT_PLAN
    assert launch.choice_of(launch.with_subscription(configs, "work", "gone"), "work") is None


def test_removing_a_configuration_sends_its_subscriptions_back_to_the_default() -> None:
    configs = launch.with_subscription(launch.with_default(two(SHORT_PLAN, REVIEW), "plan"), "work", "review")

    removed = launch.remove(configs, "review")

    assert launch.choice_of(removed, "work") is None
    assert launch.for_subscription(removed, "work") == SHORT_PLAN


def test_tray_variables_are_reserved() -> None:
    for agent in agents.ALL:
        for variable in tray_variables.tray_variables_for(agent, "/data/codex/work"):
            assert known_flags.is_reserved_variable(variable.name), variable.name

    assert any(
        variable.name == "SSH_CONNECTION" and variable.value == launch_names.SSH_VALUE
        for variable in tray_variables.tray_variables_for(AgentKind.ANTIGRAVITY, "")
    )
    claude = [variable.name for variable in tray_variables.tray_variables_for(AgentKind.CLAUDE, "")]
    assert launch_names.CLAUDE_CONFIG_DIR_VARIABLE in claude
    assert claude == [
        launch_names.CLAUDE_CONFIG_DIR_VARIABLE,
        launch_names.CLAUDE_CHROME_VARIABLE,
        launch_names.TRAY_ACCOUNT_VARIABLE,
    ]
    chrome = tray_variables.tray_variables_for(AgentKind.CLAUDE, "")[1]
    assert (chrome.value, chrome.when) == ("1", tray_variables.TrayVariableWhen.BROWSER_PROFILE)
    assert chrome.help_key == "TrayVariableClaudeCodeEnableCfc"
    assert launch_names.CLAUDE_TOKEN_VARIABLE not in claude
    assert known_flags.is_reserved_variable(launch_names.CLAUDE_TOKEN_VARIABLE)


# Beyond the C# tests


def test_a_configuration_replaced_keeps_its_place_and_a_listed_agent_keeps_an_empty_list() -> None:
    configs = two(SHORT_PLAN, REVIEW)
    renamed = dataclasses.replace(SHORT_PLAN, name="Planning")

    assert [item.name for item in launch.replace(configs, renamed).items] == ["Planning", "Review"]
    emptied = launch.with_agent(launch_presets.all_presets(), AgentKind.CODEX, launch.AGENT_CONFIGS_NONE)
    assert launch.is_empty(launch.configs_for(emptied, AgentKind.CODEX))
    filled = launch.fill_from(emptied, launch_presets.all_presets())
    assert launch.is_empty(launch.configs_for(filled, AgentKind.CODEX))
    assert launch.configs_for(launch.fill_from(launch.LAUNCH_CONFIGS_NONE, emptied), AgentKind.CLAUDE).items == (
        launch_presets.presets_for(AgentKind.CLAUDE)
    )


def test_variables_group_by_name_case_aside_the_last_value_winning() -> None:
    config = dataclasses.replace(
        PLAN,
        environment=(
            EnvVariable(name="Foo", value="1"),
            EnvVariable(name="BAR", value="2"),
            EnvVariable(name="FOO", value="3"),
        ),
    )

    assert launch_rules.environment(config) == {"Foo": "3", "BAR": "2"}


def test_preview_quotes_parts_with_spaces_and_help_keys_name_their_resources() -> None:
    config = dataclasses.replace(PLAN, arguments=(LaunchArgument(flag="--add-dir", value=" my dir "),))

    assert launch_rules.preview(AgentKind.CODEX, config) == 'codex --add-dir "my dir"'
    mode = known_flags.find(AgentKind.CLAUDE, "--permission-mode")
    assert mode is not None
    assert mode.help_key(AgentKind.CLAUDE) == "FlagClaudePermissionMode"
    assert known_flags.environment_for(AgentKind.CLAUDE)[0].help_key == "EnvAnthropicModel"
    assert known_flags.environment_for(AgentKind.CODEX) == ()
    assert tray_variables.tray_variables_for(AgentKind.CODEX, "/x")[0].help_key == "TrayVariableCodexHome"
    assert known_flags.is_reserved_flag(AgentKind.ANTIGRAVITY, "--gemini_dir=/x")


def test_long_values_and_control_characters_in_variables_are_unsafe() -> None:
    long_value = dataclasses.replace(
        PLAN, arguments=(), environment=(EnvVariable(name="FOO", value="x" * (launch_rules.MAX_VALUE_LENGTH + 1)),)
    )
    shell_value = dataclasses.replace(PLAN, arguments=(), environment=(EnvVariable(name="FOO", value="a & b"),))

    assert launch_rules.check(AgentKind.CLAUDE, long_value, [])[0].kind == LaunchProblemKind.VARIABLE_UNSAFE
    assert launch_rules.check(AgentKind.CLAUDE, shell_value, []) == ()
