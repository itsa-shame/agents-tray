"""What Settings › Launch › Method shows: the apps found (the default one checked), each subscription's choice,
and which chosen IDE still lacks the tray's plugin, which holds saving back
(UI/Components/Settings/Helpers/MethodsPage.cs)."""

from __future__ import annotations

from collections.abc import Mapping, Sequence, Set

from agents_tray.domain import agents
from agents_tray.domain import launch_methods as methods_rules
from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings.rows import LaunchMethodRow, SubscriptionMethodRow
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import AgentKind, LaunchApp, LaunchAppsSnapshot, LaunchHelperState, LaunchMethods

INHERIT_OPTION = ""
"""A subscription's choice that follows the default."""

CHOICE_SEPARATOR = "|"
"""Between a subscription's key and its choice in a select's value (`claude:main|vscode`): neither app codes nor
subscription ids hold it, and the option's test-engine id (`select-option:<value>`) stays on one line."""


def rows(
    apps: LaunchAppsSnapshot,
    methods: LaunchMethods,
    t: Texts,
    installing: Set[str],
    notes: Mapping[str, str],
) -> tuple[LaunchMethodRow, ...]:
    """The apps as radio rows; `installing` are being installed, `notes` say what the last install did."""
    chosen = methods_rules.resolve(apps, methods.default_id)
    result: list[LaunchMethodRow] = []
    for app in apps.apps:
        parts: list[str] = []
        if app.id == apps.system_id:
            parts.append(t.method_system_tag)
        if app.version:
            parts.append(app.version)
        parts.append(app.path)
        show_install = methods_rules.is_ide(app) and app.helper in (
            LaunchHelperState.MISSING,
            LaunchHelperState.OUTDATED,
        )
        if app.id in installing:
            install_text = t.installing_plugin
        else:
            install_text = t.update_plugin if app.helper == LaunchHelperState.OUTDATED else t.install_plugin
        result.append(
            LaunchMethodRow(
                app=app,
                name=t.app_name(app),
                detail=" · ".join(parts),
                is_default=app.id == chosen,
                helper_text=t.helper_state_text(app.helper),
                show_install=show_install,
                install_text=install_text,
                is_installing=app.id in installing,
                note=notes.get(app.id, ""),
            )
        )
    return tuple(result)


def subscription_rows(
    tiles: Sequence[AccountRow], apps: LaunchAppsSnapshot, methods: LaunchMethods, t: Texts
) -> tuple[SubscriptionMethodRow, ...]:
    """Each subscription with a select: the default (named) or one of the apps; an IDE without the plugin says so. A
    choice of an app this machine lacks stays listed under its code, so the select shows it."""
    default_text = t.method_default(t.app_name_in(apps, methods_rules.resolve(apps, methods.default_id)))
    result: list[SubscriptionMethodRow] = []
    for tile in tiles:
        key = key_of(tile.agent, tile.id)
        choice = methods_rules.choice_of(methods, tile.agent, tile.id)
        prefix = key + CHOICE_SEPARATOR
        options = [SelectOption(prefix + INHERIT_OPTION, default_text)]
        options.extend(SelectOption(prefix + app.id, option_text(app, t)) for app in apps.apps)
        if choice is not None and methods_rules.find(apps, choice) is None:
            options.append(SelectOption(prefix + choice, choice))
        result.append(
            SubscriptionMethodRow(
                key=key,
                name=f"{agents.display_name(tile.agent)} · {tile.name}",
                options=tuple(options),
                selected=prefix + (choice if choice is not None else INHERIT_OPTION),
            )
        )
    return tuple(result)


def blocked_by(apps: LaunchAppsSnapshot | None, methods: LaunchMethods) -> LaunchApp | None:
    """The IDE a save would leave without the plugin: the default or a subscription's method that is an IDE whose plugin
    is missing; None when nothing blocks (or the apps are not known yet)."""
    if apps is None:
        return None
    for app_id in methods_rules.app_ids(methods):
        app = methods_rules.find(apps, app_id)
        if app is not None and methods_rules.is_ide(app) and app.helper == LaunchHelperState.MISSING:
            return app
    return None


def key_of(agent: AgentKind, account_id: str) -> str:
    """A subscription's key in a select's value: the agent's code and its id."""
    return agents.code(agent) + ":" + account_id


def parse_choice(value: str) -> tuple[AgentKind, str, str | None] | None:
    """The subscription and its choice in a select's value; None when it is not one."""
    at = value.find(CHOICE_SEPARATOR)
    colon = value.find(":")
    if at <= 0 or colon <= 0 or colon > at:
        return None
    agent = agents.parse(value[:colon])
    if agent is None:
        return None
    choice = value[at + 1 :]
    return agent, value[colon + 1 : at], None if choice == INHERIT_OPTION else choice


def option_text(app: LaunchApp, t: Texts) -> str:
    """An app in a menu or a select: its name, and "(plugin needed)" for an IDE that lacks the plugin."""
    if methods_rules.is_ide(app) and app.helper == LaunchHelperState.MISSING:
        return t.format_with(t.method_plugin_needed, t.app_name(app))
    return t.app_name(app)
