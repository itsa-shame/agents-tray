"""The subscriptions page's browser profile select (UI/Components/Settings/Helpers/BrowserProfilePage.cs;
docs/chrome-profiles/PLAN.md), built from the browsers found and the profile the page shows (drafted or saved). An
option's value is `browser/folder`; none is the empty string."""

from __future__ import annotations

from agents_toolkit.domain import browsers
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    AgentKind,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    BrowserProfileInfo,
)

NONE = ""
"""The select's value for no profile."""

_CLAUDE_IN_CHROME = " · Claude in Chrome"


def key_of(profile: BrowserProfile) -> str:
    return browsers.code(profile.browser) + "/" + profile.folder


def profile_of(key: str | None) -> BrowserProfile | None:
    """The profile an option stands for; None for none or a value that is not one."""
    slash = key.find("/") if key is not None else -1
    if key is None or slash <= 0:
        return None
    browser = browsers.parse_kind(key[:slash])
    folder = key[slash + 1 :]
    if browser is None or not browsers.is_folder(folder):
        return None
    return BrowserProfile(browser=browser, folder=folder)


def options(
    inventory: BrowserInventory, chosen: BrowserProfile | None, agent: AgentKind | None, texts: Texts
) -> tuple[SelectOption[str], ...]:
    """None, then each browser's profiles ("Google Chrome · Work (Profile 2)", " · Claude in Chrome" on a Claude
    subscription's row where the extension is), then the chosen profile when the browser no longer lists it."""
    found = [SelectOption(NONE, texts.browser_profile_none)]
    for installed in inventory.browsers:
        found.extend(
            SelectOption(
                key_of(BrowserProfile(browser=installed.browser, folder=profile.folder)),
                _text(installed.browser, profile, agent),
            )
            for profile in installed.profiles
        )
    if chosen is not None and all(option.value != key_of(chosen) for option in found):
        found.append(
            SelectOption(
                key_of(chosen),
                f"{browsers.display_name(chosen.browser)} · {chosen.folder} ({texts.browser_profile_missing})",
            )
        )
    return tuple(found)


def help_for(agent: AgentKind | None, texts: Texts) -> str:
    """What the profile does for the agent: Claude in Chrome for Claude, only opened for the others."""
    match agent:
        case AgentKind.CLAUDE:
            return texts.browser_profile_help_claude
        case AgentKind.CODEX:
            return texts.browser_profile_help_codex
        case AgentKind.ANTIGRAVITY:
            return texts.browser_profile_help_antigravity
        case _:
            return ""


def browser_for_new(inventory: BrowserInventory, chosen: BrowserProfile | None) -> BrowserKind | None:
    """The browser a new profile is made in: the chosen profile's when it is found, else the first found; None when
    none is installed."""
    if not inventory.browsers:
        return None
    if chosen is not None and any(found.browser == chosen.browser for found in inventory.browsers):
        return chosen.browser
    return inventory.browsers[0].browser


def _text(browser: BrowserKind, profile: BrowserProfileInfo, agent: AgentKind | None) -> str:
    name = profile.name if profile.name == profile.folder else f"{profile.name} ({profile.folder})"
    mark = _CLAUDE_IN_CHROME if agent == AgentKind.CLAUDE and profile.has_claude_extension else ""
    return f"{browsers.display_name(browser)} · {name}{mark}"
