"""The app's settings: defaults, where "New agent" starts, and the stored codes of its plain values
(Domain/Config/AppConfig.cs, Language.cs: LanguageCodes, TerminalTargets.cs, SubscriptionViews.cs)."""

from __future__ import annotations

from agents_toolkit.domain import history, hotkeys, launch_methods, launch_presets, pinned, tile_looks, version_prefs
from agents_toolkit.domain.text import equals_ignore_case, lower_invariant, trim
from agents_toolkit.protocol.models import AgentKind, AppConfig, Language, TerminalTarget, TileMode

ALL_LANGUAGES: tuple[Language, ...] = (Language.EN, Language.RU)
"""LanguageCodes.All: every language the app speaks, in menu order."""


def defaults(user_home: str) -> AppConfig:
    """AppConfig.Defaults: English, the user's home folder, a new terminal window, Claude, no folder pinned, the launch
    presets."""
    return AppConfig(
        language=Language.EN,
        home=user_home,
        terminal=TerminalTarget.NEW_WINDOW,
        terminal_app=None,
        default_agent=AgentKind.CLAUDE,
        pinned_folder=None,
        last_folder=None,
        hotkeys=hotkeys.NONE,
        subscription_view=None,
        tiles=tile_looks.NONE,
        history=history.NONE,
        pinned_sessions=pinned.NONE,
        versions=version_prefs.NONE,
        launch_configs=launch_presets.all_presets(),
        launch_methods=launch_methods.NONE,
    )


def default_folder(config: AppConfig) -> str:
    """AppConfig.DefaultFolder: where "New agent" starts: the pinned folder, else the last one, else home."""
    if config.pinned_folder is not None:
        return config.pinned_folder
    return config.last_folder if config.last_folder is not None else config.home


# LanguageCodes


def parse_language(code: str | None) -> Language:
    """Russian for "ru" (case and surrounding white space aside); anything else English."""
    return Language.RU if code is not None and equals_ignore_case(trim(code), "ru") else Language.EN


def language_code(language: Language) -> str:
    return "ru" if language == Language.RU else "en"


# TerminalTargets


def terminal_target_code(terminal: TerminalTarget) -> str:
    """The stored code: "newWindow" or "newTab"."""
    return "newTab" if terminal == TerminalTarget.NEW_TAB else "newWindow"


def parse_terminal_target(code: str | None) -> TerminalTarget | None:
    """Case aside; None for a code it does not know."""
    match lower_invariant(trim(code)) if code is not None else None:
        case "newwindow":
            return TerminalTarget.NEW_WINDOW
        case "newtab":
            return TerminalTarget.NEW_TAB
        case _:
            return None


# SubscriptionViews


def subscription_view_code(view: TileMode) -> str:
    """The stored code of the subscription view: "tiles", "icons" or "list"."""
    match view:
        case TileMode.TWO_ROWS:
            return "icons"
        case TileMode.LIST:
            return "list"
        case _:
            return "tiles"


def parse_subscription_view(code: str | None) -> TileMode | None:
    """Case aside; None for a code it does not know."""
    match lower_invariant(trim(code)) if code is not None else None:
        case "tiles":
            return TileMode.ROW
        case "icons":
            return TileMode.TWO_ROWS
        case "list":
            return TileMode.LIST
        case _:
            return None
