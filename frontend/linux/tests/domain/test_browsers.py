"""A subscription's browser profile (Domain/Config/Browsers: BrowserProfile.IsFolder, BrowserProfiles, BrowserKinds)."""

from __future__ import annotations

import dataclasses

import pytest

from agents_toolkit.domain import browsers, draft
from agents_toolkit.domain.config import defaults
from agents_toolkit.protocol.models import BrowserKind, BrowserProfile, SettingsDraft, SubscriptionBrowser

WORK = BrowserProfile(browser=BrowserKind.CHROME, folder="Profile 2")
EDGE = BrowserProfile(browser=BrowserKind.EDGE, folder="Default")


@pytest.mark.parametrize("folder", ["Default", "Profile 2", "AgentsToolkit-work", "x" * 100])
def test_a_profile_folder_is_one_plain_path_segment(folder: str) -> None:
    assert browsers.is_folder(folder)


@pytest.mark.parametrize(
    "folder", [None, "", " ", ".", "..", "a/b", "a\\b", "C:x", 'a"b', "a\nb", " Default", "Default ", "x" * 101]
)
def test_anything_else_is_not_a_profile_folder(folder: str | None) -> None:
    assert not browsers.is_folder(folder)


def test_a_code_names_its_browser_case_and_spaces_aside() -> None:
    assert browsers.parse_kind(" Edge ") is BrowserKind.EDGE
    assert browsers.parse_kind("firefox") is None and browsers.parse_kind(None) is None
    assert [browsers.code(kind) for kind in BrowserKind] == ["chrome", "edge"]
    assert browsers.display_name(BrowserKind.CHROME) == "Google Chrome"
    assert browsers.display_name(BrowserKind.EDGE) == "Microsoft Edge"


def test_a_profile_is_set_replaced_and_cleared_by_the_subscription_key_and_kept_in_key_order() -> None:
    chosen = browsers.with_profile(browsers.NONE, "work", WORK)
    chosen = browsers.with_profile(chosen, "build-server/main", EDGE)
    chosen = browsers.with_profile(chosen, "alpha", EDGE)

    assert [entry.key for entry in chosen] == ["alpha", "build-server/main", "work"]
    assert chosen[1] == SubscriptionBrowser(account_id="main", profile=EDGE, machine_id="build-server")
    assert browsers.profile_for(chosen, "work") == WORK and browsers.profile_for(chosen, "other") is None
    replaced = browsers.with_profile(chosen, "work", EDGE)
    assert browsers.profile_for(replaced, "work") == EDGE and len(replaced) == 3
    assert [entry.key for entry in browsers.with_profile(replaced, "work", None)] == ["alpha", "build-server/main"]


def test_a_bad_key_or_folder_leaves_the_profiles_as_they_are() -> None:
    chosen = browsers.with_profile(browsers.NONE, "work", WORK)

    assert browsers.with_profile(chosen, "not a key", EDGE) == chosen
    assert browsers.with_profile(chosen, "work", BrowserProfile(browser=BrowserKind.EDGE, folder="../x")) == chosen


def test_profiles_are_equal_when_each_subscription_has_the_same_one_in_any_order() -> None:
    first = browsers.with_profile(browsers.with_profile(browsers.NONE, "a", WORK), "b", EDGE)
    second = tuple(reversed(first))

    assert browsers.equals(first, second)
    assert not browsers.equals(first, first[:1])


def test_the_draft_keeps_the_profiles_only_when_they_differ_from_the_saved_ones_and_applies_them() -> None:
    config = dataclasses.replace(defaults("/home/user"), browsers=browsers.with_profile(browsers.NONE, "work", WORK))
    same = SettingsDraft(browsers=tuple(reversed(config.browsers)))
    other = SettingsDraft(browsers=browsers.with_profile(config.browsers, "work", EDGE))

    assert draft.against(same, config, None).browsers is None
    assert draft.against(other, config, None) == other
    assert draft.apply_to(other, config).browsers == other.browsers
    assert draft.apply_to(SettingsDraft(), config).browsers == config.browsers
