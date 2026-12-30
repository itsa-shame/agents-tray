"""A subscription's browser profile (Domain/Config/Browsers/BrowserProfile.cs, BrowserProfiles.cs, BrowserKinds.cs,
BrowserInventory.cs; docs/chrome-profiles/PLAN.md).

AppConfig.browsers holds the profile chosen for each subscription, by its key (SubscriptionKeys): the tray opens it,
and a Claude subscription with one starts with Claude in Chrome on. A subscription without an entry has none. The
functions take the tuple and return a new one, ordered by key, as the store keeps it.
"""

from __future__ import annotations

import unicodedata
from collections.abc import Iterable

from agents_toolkit.domain import subscription_keys
from agents_toolkit.protocol.models import BrowserInventory, BrowserKind, BrowserProfile, SubscriptionBrowser

MAX_FOLDER_LENGTH = 100
"""BrowserProfile.MaxFolderLength: longer folder names are not taken."""

MAX_ENTRIES = 256
"""BrowserProfiles.MaxEntries: more entries than this in the settings are ignored."""

NONE: tuple[SubscriptionBrowser, ...] = ()
NO_BROWSERS = BrowserInventory()
"""BrowserInventory.None: neither Chrome nor Edge is installed."""

_FOLDER_FORBIDDEN = frozenset('/\\:"')


def code(browser: BrowserKind) -> str:
    """BrowserKinds.Code: the stored code (`chrome`, `edge`)."""
    return browser.value


def parse_kind(text: str | None) -> BrowserKind | None:
    """BrowserKinds.Parse: the browser a code names (case and surrounding white space aside); None for anything else."""
    wanted = text.strip().lower() if text is not None else None
    return next((browser for browser in BrowserKind if browser.value == wanted), None)


def display_name(browser: BrowserKind) -> str:
    """BrowserKinds.DisplayName."""
    return "Microsoft Edge" if browser == BrowserKind.EDGE else "Google Chrome"


def is_folder(folder: str | None) -> bool:
    """BrowserProfile.IsFolder: one path segment, no separators or control characters, not `.` or `..`; it goes on
    the browser's command line and into the store."""
    return (
        folder is not None
        and bool(folder.strip())
        and len(folder) <= MAX_FOLDER_LENGTH
        and folder.strip() == folder
        and folder not in (".", "..")
        and not any(unicodedata.category(char) == "Cc" or char in _FOLDER_FORBIDDEN for char in folder)
    )


def profile_for(browsers: Iterable[SubscriptionBrowser], key: str) -> BrowserProfile | None:
    """BrowserProfiles.For: the subscription's profile; None when it has none."""
    return next((entry.profile for entry in browsers if entry.key == key), None)


def with_profile(
    browsers: Iterable[SubscriptionBrowser], key: str, profile: BrowserProfile | None
) -> tuple[SubscriptionBrowser, ...]:
    """BrowserProfiles.With: the subscription's profile set, or cleared with None; a key that is not a subscription's
    or a folder that is not a profile's leaves the profiles as they are."""
    current = tuple(browsers)
    kept = tuple(entry for entry in current if entry.key != key)
    if profile is None:
        return _ordered(kept)
    parts = subscription_keys.split(key)
    if parts is None or not is_folder(profile.folder):
        return _ordered(current)
    entry = SubscriptionBrowser(account_id=parts.account_id, profile=profile, machine_id=parts.machine_id)
    return _ordered((*kept, entry))


def equals(first: Iterable[SubscriptionBrowser], second: Iterable[SubscriptionBrowser]) -> bool:
    """BrowserProfiles equality: the same profile for each subscription, in any order."""
    return {entry.key: entry.profile for entry in first} == {entry.key: entry.profile for entry in second}


def _ordered(browsers: tuple[SubscriptionBrowser, ...]) -> tuple[SubscriptionBrowser, ...]:
    return tuple(sorted(browsers, key=lambda entry: entry.key))
