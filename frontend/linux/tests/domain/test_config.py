"""Settings defaults, version prefs and stored codes (Domain.Tests/Config/AppConfigTests.cs,
AgentVersionPrefsTests.cs; Domain.Tests/Agents/AgentKindsTests.cs)."""

from __future__ import annotations

import dataclasses

import pytest

from agents_toolkit.domain import agents, config, launch, launch_presets, version_prefs
from agents_toolkit.protocol.models import AgentKind, AgentVersionPref, Language, TerminalTarget, TileMode

HOME = "/home/user"


def test_config_defaults_start_agents_in_the_profile_folder() -> None:
    defaults = config.defaults(HOME)

    assert config.default_folder(defaults) == HOME
    assert defaults.pinned_folder is None
    assert defaults.last_folder is None
    assert defaults.language == Language.EN
    assert defaults.terminal == TerminalTarget.NEW_WINDOW
    assert dict(defaults.launch_configs) == dict(launch_presets.all_presets())


def test_agents_start_in_the_pinned_folder_else_the_last_one_else_home() -> None:
    defaults = config.defaults(HOME)
    used = dataclasses.replace(defaults, last_folder="/home/user/projects/site")
    pinned = dataclasses.replace(used, pinned_folder="/home/user/projects/shop")

    assert config.default_folder(used) == "/home/user/projects/site"
    assert config.default_folder(pinned) == "/home/user/projects/shop"
    assert config.default_folder(dataclasses.replace(pinned, pinned_folder=None)) == "/home/user/projects/site"


def test_an_entry_set_back_to_nothing_leaves_the_prefs() -> None:
    versions = version_prefs.with_pref(
        version_prefs.NONE, AgentKind.CODEX, AgentVersionPref(install="/usr/local/bin/codex", pinned=None)
    )
    versions = version_prefs.with_pref(versions, AgentKind.CODEX, version_prefs.NONE_PREF)

    assert version_prefs.is_empty(versions)
    assert versions == version_prefs.NONE


def test_a_pref_reads_back_and_a_missing_one_is_empty() -> None:
    pref = AgentVersionPref(install="/usr/local/bin/codex", pinned="0.172.0")
    versions = version_prefs.with_pref(version_prefs.NONE, AgentKind.CODEX, pref)

    assert version_prefs.pref_for(versions, AgentKind.CODEX) == pref
    assert version_prefs.is_empty_pref(version_prefs.pref_for(versions, AgentKind.CLAUDE))


@pytest.mark.parametrize(
    ("chosen", "installed", "expected"),
    [
        (AgentKind.CODEX, (AgentKind.CLAUDE, AgentKind.CODEX), AgentKind.CODEX),
        (AgentKind.CLAUDE, (AgentKind.CODEX, AgentKind.ANTIGRAVITY), AgentKind.CODEX),
        (AgentKind.CODEX, (AgentKind.ANTIGRAVITY,), AgentKind.ANTIGRAVITY),
        (AgentKind.ANTIGRAVITY, (), AgentKind.ANTIGRAVITY),
    ],
)
def test_the_launch_default_is_the_chosen_agent_while_installed_else_the_first_installed_one(
    chosen: AgentKind, installed: tuple[AgentKind, ...], expected: AgentKind
) -> None:
    assert agents.launch_default(chosen, installed) == expected


def test_every_agent_has_a_stored_code_a_display_name_and_a_command_name() -> None:
    assert [agents.code(agent) for agent in agents.ALL] == ["claude", "codex", "antigravity"]
    assert [agents.display_name(agent) for agent in agents.ALL] == ["Claude", "Codex", "Antigravity"]
    assert [agents.command_name(agent) for agent in agents.ALL] == ["claude", "codex", "agy"]


def test_language_codes() -> None:
    assert config.ALL_LANGUAGES == (Language.EN, Language.RU)
    assert config.parse_language(" RU ") == Language.RU
    assert config.parse_language("de") == Language.EN
    assert config.parse_language(None) == Language.EN
    assert [config.language_code(language) for language in config.ALL_LANGUAGES] == ["en", "ru"]


def test_terminal_target_codes_read_back_case_aside() -> None:
    for target in TerminalTarget:
        assert config.parse_terminal_target(config.terminal_target_code(target)) == target
    assert config.parse_terminal_target(" NEWTAB ") == TerminalTarget.NEW_TAB
    assert config.parse_terminal_target("tab") is None
    assert config.parse_terminal_target(None) is None


def test_subscription_view_codes_read_back_case_aside() -> None:
    assert [config.subscription_view_code(view) for view in TileMode] == ["tiles", "icons", "list"]
    for view in TileMode:
        assert config.parse_subscription_view(config.subscription_view_code(view)) == view
    assert config.parse_subscription_view(" Icons") == TileMode.TWO_ROWS
    assert config.parse_subscription_view("grid") is None
    assert config.parse_subscription_view(None) is None


def test_the_defaults_list_every_agent_with_its_presets_and_no_default() -> None:
    defaults = config.defaults(HOME)

    for agent in agents.ALL:
        configs = launch.configs_for(defaults.launch_configs, agent)
        assert configs.items == launch_presets.presets_for(agent)
        assert configs.default_id is None
