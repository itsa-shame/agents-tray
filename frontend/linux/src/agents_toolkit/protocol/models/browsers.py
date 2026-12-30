"""The browsers of this computer and a subscription's profile (docs/protocol/types.md, Browsers; Domain/Config/Browsers):
BrowserProfile, SubscriptionBrowser, BrowserInventory, InstalledBrowser, BrowserProfileInfo, NewBrowserProfile."""

from __future__ import annotations

from dataclasses import dataclass

from .._wire import BOOL, STR, Field, enum_of, list_of, obj, opt, register
from .accounts import subscription_key
from .enums import BrowserKind
from .launch import LAUNCH_OUTCOME_CODEC, LaunchOutcome


@dataclass(frozen=True, slots=True, kw_only=True)
class BrowserProfile:
    """The browser and the profile's folder under its user data folder (`Default`, `Profile 2`, ...), as
    `--profile-directory` takes it."""

    browser: BrowserKind
    folder: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SubscriptionBrowser:
    """A subscription's browser profile, by the subscription (its machine, none = this computer, and its id)."""

    account_id: str
    profile: BrowserProfile
    machine_id: str | None = None

    @property
    def key(self) -> str:
        """Not on the wire: the subscription's key (its id on this computer)."""
        return subscription_key(self.machine_id, self.account_id)


@dataclass(frozen=True, slots=True, kw_only=True)
class BrowserProfileInfo:
    """A profile of an installed browser as its `Local State` lists it."""

    folder: str
    name: str
    has_claude_extension: bool = False


@dataclass(frozen=True, slots=True, kw_only=True)
class InstalledBrowser:
    """A browser found on this computer and its profiles, the default one first."""

    browser: BrowserKind
    profiles: tuple[BrowserProfileInfo, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class BrowserInventory:
    """The browsers found on this computer (`browsers.list`); none when neither is installed."""

    browsers: tuple[InstalledBrowser, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class NewBrowserProfile:
    """A new profile made for a subscription (`browsers.create`): null when the browser could not start."""

    profile: BrowserProfile | None = None
    outcome: LaunchOutcome


register(
    BrowserProfile,
    (
        Field("browser", "browser", enum_of(BrowserKind)),
        Field("folder", "folder", STR),
    ),
)


register(
    SubscriptionBrowser,
    (
        Field("account_id", "accountId", STR),
        Field("profile", "profile", obj(BrowserProfile)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    BrowserProfileInfo,
    (
        Field("folder", "folder", STR),
        Field("name", "name", STR),
        Field("has_claude_extension", "hasClaudeExtension", BOOL),
    ),
)


register(
    InstalledBrowser,
    (
        Field("browser", "browser", enum_of(BrowserKind)),
        Field("profiles", "profiles", list_of(obj(BrowserProfileInfo))),
    ),
)


register(
    BrowserInventory,
    (Field("browsers", "browsers", list_of(obj(InstalledBrowser))),),
)


register(
    NewBrowserProfile,
    (
        Field("profile", "profile", opt(obj(BrowserProfile))),
        Field("outcome", "outcome", LAUNCH_OUTCOME_CODEC),
    ),
)
