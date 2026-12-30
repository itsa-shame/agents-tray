"""The texts' properties and methods (UI.Tests/Resources/TextsTests.cs, the freeze cases of VersionsPageTests.cs)."""

from __future__ import annotations

import enum
from dataclasses import dataclass
from datetime import UTC, datetime

import pytest

from agents_toolkit.presentation.text_base import MissingTextError
from agents_toolkit.presentation.texts import FolderFormTexts, state_texts, texts_for
from agents_toolkit.protocol.models import (
    Account,
    AccountError,
    AgentKind,
    HotkeyAction,
    InstallMethod,
    Language,
    SeedItem,
    SwitchBlock,
    TileColor,
    TileMode,
)

EN = texts_for(Language.EN)
RU = texts_for(Language.RU)
EPOCH = datetime(1970, 1, 1, tzinfo=UTC)


# Stand-ins of the C# Domain's launch types (Domain/Launch/Configurations), by their shape.
class When(enum.Enum):
    OTHER_SUBSCRIPTION = enum.auto()
    ALWAYS = enum.auto()
    FROZEN = enum.auto()
    BROWSER_PROFILE = enum.auto()


class PascalWhen(enum.Enum):
    OtherSubscription = 0  # C#'s spelling of the member, which the texts accept too


class ProblemKind(enum.Enum):
    NAME_EMPTY = enum.auto()
    FLAG_RESERVED = enum.auto()
    VALUE_NOT_A_CHOICE = enum.auto()
    VARIABLE_UNSAFE = enum.auto()


@dataclass(frozen=True, slots=True)
class TrayVariable:
    name: str
    value: str
    when: When | PascalWhen


@dataclass(frozen=True, slots=True)
class FlagSpec:
    flag: str


@dataclass(frozen=True, slots=True)
class EnvSpec:
    name: str


@dataclass(frozen=True, slots=True)
class LaunchProblem:
    kind: ProblemKind
    index: int
    subject: str


@dataclass(frozen=True, slots=True)
class Config:
    language: Language


@dataclass(frozen=True, slots=True)
class State:
    config: Config


def test_session_counts_follow_each_language() -> None:
    assert EN.session_count(1) == "1 session"
    assert EN.session_count(3) == "3 sessions"
    assert RU.session_count(1) == "1 сессия"
    assert RU.session_count(3) == "3 сессии"
    assert RU.session_count(5) == "5 сессий"


def test_tooltip_mentions_working_sessions_only_when_there_are_any() -> None:
    assert EN.tooltip(2, 1) == "Agents · 2 sessions · 1 working"
    assert EN.tooltip(3, 1, 2) == "Agents · 3 sessions · 1 working · 2 waiting for you"
    assert EN.tooltip(1, 0, 0, 1) == "Agents · 1 session · 1 finished"
    assert EN.tooltip(2, 0) == "Agents · 2 sessions"
    assert EN.tooltip(0, 0) == "Agents · no active sessions"


def test_session_summary_names_working_and_idle_sessions_that_exist() -> None:
    assert EN.session_summary(2, 1) == "2 working · 1 idle"
    assert EN.session_summary(0, 3) == "3 idle"
    assert EN.session_summary(2, 0) == "2 working"
    assert EN.session_summary(0, 0) == ""

    assert RU.session_summary(1, 3) == "1 работает · 3 ждут"
    assert RU.session_summary(5, 0) == "5 работают"
    assert RU.session_summary(0, 21) == "21 ждёт"


def test_hotkey_actions_have_names() -> None:
    assert EN.hotkey_action_name(HotkeyAction.TOGGLE_CARD) == "Open or close the card"
    assert EN.hotkey_action_name(HotkeyAction.NEW_AGENT) == "New agent"
    assert RU.hotkey_action_name(HotkeyAction.HISTORY) == "История сессий"


def test_each_language_is_named_in_itself() -> None:
    assert EN.language_name == "English"
    assert RU.language_name == "Русский"
    assert (EN.language, RU.language) == (Language.EN, Language.RU)


def test_account_error_texts_exist_for_every_error() -> None:
    for error in AccountError:
        assert RU.error_text(error).strip()
    assert RU.error_text(AccountError.NAME_TAKEN) == "Такое название уже есть"


def test_the_main_account_keeps_its_translated_name_until_renamed() -> None:
    main = Account(id="main", name="Main", is_main=True, created_at=EPOCH, agent=AgentKind.CLAUDE)
    work = Account(id="work", name="Work", is_main=False, created_at=EPOCH, agent=AgentKind.CLAUDE)
    renamed = Account(id="main", name="Home", is_main=True, created_at=EPOCH, agent=AgentKind.CLAUDE)

    assert RU.account_name(main) == "Основная"
    assert RU.account_name(work) == "Work"
    assert RU.account_name(renamed) == "Home"


def test_the_state_s_texts_follow_its_language() -> None:
    assert state_texts(State(Config(Language.EN))).app_title == "Agents"
    assert state_texts(State(Config(Language.RU))).app_title == "Агенты"


def test_texts_for_gives_one_instance_per_language() -> None:
    assert texts_for(Language.RU) is RU
    assert texts_for(Language.EN) is EN


def test_a_missing_text_is_a_mistake_in_the_resources() -> None:
    with pytest.raises(MissingTextError, match="'NoSuchText' is missing from the ru resources"):
        RU.text("NoSuchText")


def test_formatted_texts_fill_their_values() -> None:
    assert EN.search_range_text(31, 60, 245) == "31–60 of 245"
    assert RU.search_range_text(31, 60, 245) == "31–60 из 245"
    assert EN.show_hidden_tiles_count(2) == "Show hidden tiles (2)"
    assert EN.automatic_terminal("kitty") == "Automatic: kitty"
    assert EN.tile_background_for("Work") == "Background of “Work”:"
    assert RU.tile_background_for("Work") == "Фон «Work»:"
    assert EN.format_with(EN.feed_error, "offline") == "Could not load the versions: offline"
    assert EN.format_with(EN.frozen_drift, "2.1.330", "2.1.332") == "Frozen at 2.1.330, but 2.1.332 is installed now."


def test_views_and_tile_colours_have_names() -> None:
    assert [EN.view_name(view) for view in TileMode] == ["Tiles", "Icons", "List"]
    names = [RU.tile_color_name(color) for color in TileColor]
    assert len(set(names)) == len(TileColor)
    assert names[0] == RU.tile_color_none
    assert EN.tile_color_name(TileColor.TEAL) == "Teal"


def test_install_methods_have_names() -> None:
    names = [EN.method_name(method) for method in InstallMethod]
    assert len(set(names)) == len(InstallMethod)
    assert EN.method_name(InstallMethod.WIN_GET) == "WinGet"
    assert EN.method_name(InstallMethod.OTHER) == EN.method_other


def test_blocked_switches_and_uninstalls_say_why() -> None:
    assert EN.switch_block_text(SwitchBlock.TOOL_MISSING, "npm") == "npm was not found."
    assert EN.switch_block_text(SwitchBlock.TOOL_MISSING, None) == " was not found."
    assert EN.switch_block_text(SwitchBlock.HOMEBREW_KEEPS_NEWEST, None) == EN.switch_homebrew
    assert EN.switch_block_text(SwitchBlock.UNKNOWN_INSTALL, None) == EN.switch_unknown
    assert EN.uninstall_block_text(SwitchBlock.SYSTEM_PACKAGE, None) == EN.uninstall_system_package
    assert EN.uninstall_block_text(SwitchBlock.TOOL_MISSING, "brew") == "brew was not found."
    assert EN.uninstall_block_text(SwitchBlock.HOMEBREW_KEEPS_NEWEST, None) == EN.uninstall_unknown


def test_freeze_help_names_what_freezing_writes() -> None:
    claude = EN.freeze_help(AgentKind.CLAUDE, ["/home/user/.claude/settings.json"])
    agy = EN.freeze_help(AgentKind.ANTIGRAVITY, ["/a", "/b"])

    assert claude == (
        "Writes DISABLE_AUTOUPDATER=1 into /home/user/.claude/settings.json; switching versions keeps working."
    )
    assert agy.startswith("Sets AGY_CLI_DISABLE_AUTO_UPDATE=true in /a, /b")
    assert EN.freeze_help(AgentKind.CODEX, []) == EN.freeze_nothing


def test_codex_freeze_counts_its_folders() -> None:
    places = [
        "/home/user/.codex/config.toml",
        "/home/user/.codex/app-server-daemon/settings.json",
        "/data/codex/work/config.toml",
    ]
    assert EN.freeze_help(AgentKind.CODEX, places) == (
        "Turns off the update check in config.toml of every Codex folder (2) and the app-server daemon's own updater."
    )


def test_seed_items_are_named_or_fall_back_to_their_path() -> None:
    known = SeedItem(key="codex-config", relative_path="config.toml", is_folder=False)
    unknown = SeedItem(key="codex-other", relative_path="other.json", is_folder=False)

    assert EN.seed_name(known) == "Settings (config.toml): model, MCP servers, trusted projects"
    assert EN.seed_name(unknown) == "other.json"


def test_folder_forms_warn_only_for_antigravity() -> None:
    agy = EN.folder_form(AgentKind.ANTIGRAVITY)
    codex = EN.folder_form(AgentKind.CODEX)

    assert agy == FolderFormTexts(
        EN.agy_add_title, EN.agy_add_help, EN.agy_add_warning, EN.agy_copy_field, EN.agy_seed_nothing
    )
    assert agy.warning.startswith("Risk to your Google account")
    assert (codex.title, codex.warning, codex.nothing) == (EN.codex_add_title, "", EN.codex_seed_nothing)


def test_agent_default_names_the_configuration_or_none() -> None:
    assert EN.agent_default("Plan") == "Agent default (Plan)"
    assert EN.agent_default(None) == "Agent default (none)"
    assert RU.agent_default("Plan") == "Как у агента (Plan)"


def test_tray_variables_say_what_they_are_for_and_when() -> None:
    folder = TrayVariable("CLAUDE_CONFIG_DIR", "<subscription folder>", When.OTHER_SUBSCRIPTION)
    frozen = TrayVariable("AGY_CLI_DISABLE_AUTO_UPDATE", "true", When.FROZEN)
    always = TrayVariable("AGENTS_TOOLKIT_ACCOUNT", "<subscription>", When.ALWAYS)

    assert EN.tray_variable_help(folder) == (
        "The subscription's own Claude Code folder: its sign-in, settings and sessions. "
        "(for subscriptions besides the main one)"
    )
    assert EN.tray_variable_help(frozen).endswith("(while updates are frozen (Installations))")
    chrome = TrayVariable("CLAUDE_CODE_ENABLE_CFC", "1", When.BROWSER_PROFILE)
    assert EN.tray_variable_help(chrome) == (
        "Claude in Chrome on: the extension in the subscription's browser profile connects to this session. "
        "(for a subscription with a browser profile)"
    )
    assert RU.tray_variable_help(chrome).endswith("(для подписки с профилем браузера)")
    assert RU.tray_variable_help(always).endswith("(при каждом запуске из трея)")


def test_tray_variable_moments_match_by_member_name_in_any_spelling() -> None:
    codex = TrayVariable("CODEX_HOME", "/data/codex/work", PascalWhen.OtherSubscription)
    assert EN.tray_variable_help(codex).endswith("(for subscriptions besides the main one)")


def test_known_flags_and_variables_have_their_help() -> None:
    assert EN.flag_help(AgentKind.CLAUDE, FlagSpec("--permission-mode")) == "Permission mode the session starts in."
    assert RU.flag_help(AgentKind.CODEX, FlagSpec("--ask-for-approval")).strip()
    assert RU.flag_help(AgentKind.ANTIGRAVITY, FlagSpec("--add-dir")).strip()
    assert EN.env_help(EnvSpec("ANTHROPIC_MODEL")) == "The model to use."
    assert RU.env_help(EnvSpec("HTTPS_PROXY")).strip()


def test_an_unknown_flag_has_no_help() -> None:
    with pytest.raises(MissingTextError):
        EN.flag_help(AgentKind.CLAUDE, FlagSpec("--no-such-flag"))


def test_problems_name_the_flag_or_variable() -> None:
    reserved = LaunchProblem(ProblemKind.FLAG_RESERVED, 0, "--model")
    assert EN.problem_text(reserved) == "--model: the tray sets this itself."
    assert RU.problem_text(reserved) == "--model: это трей задаёт сам."
    assert EN.problem_text(LaunchProblem(ProblemKind.NAME_EMPTY, 0, "")) == EN.format_with(EN.problem_name_empty, "")
    choice = LaunchProblem(ProblemKind.VALUE_NOT_A_CHOICE, 1, "--effort")
    assert EN.problem_text(choice) == EN.format_with(EN.problem_value_not_a_choice, "--effort")
    unsafe = LaunchProblem(ProblemKind.VARIABLE_UNSAFE, 2, "FOO")
    assert EN.problem_text(unsafe) == EN.format_with(EN.problem_variable_unsafe, "FOO")
