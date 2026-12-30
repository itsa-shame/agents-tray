"""The launch methods' rules (LaunchMethodsTests.cs)."""

from __future__ import annotations

import dataclasses

import pytest

from agents_toolkit.domain import config as config_rules
from agents_toolkit.domain import draft as drafts
from agents_toolkit.domain import launch_methods
from agents_toolkit.protocol.models import AgentKind, LaunchAppsSnapshot, LaunchMethodChoice, SettingsDraft


def test_a_subscription_follows_the_default_until_it_has_its_own() -> None:
    methods = launch_methods.with_default(launch_methods.NONE, "wezterm")

    assert launch_methods.for_subscription(methods, AgentKind.CLAUDE, "work") == "wezterm"
    assert launch_methods.choice_of(methods, AgentKind.CLAUDE, "work") is None

    own = launch_methods.with_subscription(methods, AgentKind.CLAUDE, "work", "rider")

    assert launch_methods.for_subscription(own, AgentKind.CLAUDE, "work") == "rider"
    assert launch_methods.for_subscription(own, AgentKind.CODEX, "work") == "wezterm"
    cleared = launch_methods.with_subscription(own, AgentKind.CLAUDE, "work", None)
    assert launch_methods.for_subscription(cleared, AgentKind.CLAUDE, "work") == "wezterm"


def test_no_default_is_the_system_terminal() -> None:
    assert launch_methods.for_subscription(launch_methods.NONE, AgentKind.CLAUDE, "main") is None
    assert launch_methods.with_default(launch_methods.NONE, "Not A Code").default_id is None
    apps = LaunchAppsSnapshot(apps=(), system_id=launch_methods.LINUX_TERMINAL)
    assert launch_methods.resolve(apps, None) == launch_methods.LINUX_TERMINAL


@pytest.mark.parametrize(
    ("app_id", "valid"),
    [
        ("vscode", True),
        ("jetbrains-ab", True),
        ("xfce4-terminal", True),
        ("VSCode", False),
        ("-x", False),
        ("a--b", False),
        ("", False),
    ],
)
def test_codes_are_lower_case_words_joined_by_dashes(app_id: str, valid: bool) -> None:
    assert launch_methods.is_id(app_id) is valid


def test_bad_choices_are_dropped_and_equal_ones_compare_equal_in_any_order() -> None:
    read = launch_methods.of(
        "kitty",
        (
            LaunchMethodChoice(agent=AgentKind.CODEX, account_id="team", app_id="rider"),
            LaunchMethodChoice(agent=AgentKind.CLAUDE, account_id="work", app_id="vscode"),
            LaunchMethodChoice(agent=AgentKind.CODEX, account_id="other", app_id="Bad Code"),
        ),
    )

    assert [choice.agent for choice in read.subscriptions] == [AgentKind.CLAUDE, AgentKind.CODEX]
    reordered = dataclasses.replace(read, subscriptions=tuple(reversed(read.subscriptions)))
    assert launch_methods.equals(read, reordered)
    assert launch_methods.app_ids(read) == ("kitty", "vscode", "rider")


def test_the_draft_keeps_the_methods_only_when_they_differ() -> None:
    config = config_rules.defaults("/home/user")
    methods = launch_methods.with_default(launch_methods.NONE, "vscode")

    assert drafts.against(SettingsDraft(methods=launch_methods.NONE), config, None).methods is None
    assert drafts.against(SettingsDraft(methods=methods), config, None).methods == methods
    assert drafts.apply_to(SettingsDraft(methods=methods), config).launch_methods == methods
