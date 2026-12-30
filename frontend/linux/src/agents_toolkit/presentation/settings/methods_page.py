"""What Settings › Launch › Method shows: a select of the subscriptions ("All subscriptions" first: the default
method), the table of the methods found with the picked one's choice checked, and which chosen IDE still lacks the
tray's plugin (saving waits for it) (UI/Components/Settings/Helpers/MethodsPage.cs)."""

from __future__ import annotations

from collections.abc import Mapping, Sequence, Set

from agents_toolkit.domain import agents
from agents_toolkit.domain import launch_methods as methods_rules
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings.rows import LaunchMethodRow
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentKind, LaunchApp, LaunchAppsSnapshot, LaunchHelperState, LaunchMethods

ALL_SCOPE = ""
"""The select's "All subscriptions": the table then sets the default method."""

INHERIT_ROW_ID = "default"
"""The row of a subscription's table that follows the default ("Default (…)"): not an app's code."""


def scope_options(tiles: Sequence[AccountRow], t: Texts) -> tuple[SelectOption[str], ...]:
    """ "All subscriptions", then each subscription as `Agent · Name` under its key (a server's named with its
    machine: "Main (build box)")."""
    return (
        SelectOption(ALL_SCOPE, t.method_scope_all),
        *(
            SelectOption(key_of(tile.agent, tile.key), f"{agents.display_name(tile.agent)} · {tile.list_name}")
            for tile in tiles
        ),
    )


def rows(
    apps: LaunchAppsSnapshot,
    methods: LaunchMethods,
    scope: str,
    t: Texts,
    installing: Set[str],
    notes: Mapping[str, str],
) -> tuple[LaunchMethodRow, ...]:
    """The table of `scope`: for all subscriptions the apps, the default checked (the system's terminal while none is
    chosen); for a subscription "Default (…)" first, checked while it has no method of its own, then the apps, then its
    choice of an app this computer lacks. `installing` are being installed, `notes` say what the last install did."""
    subscription = parse_key(scope)
    if subscription is None:
        chosen = methods_rules.resolve(apps, methods.default_id)
        return tuple(_app_row(apps, app, app.id == chosen, t, installing, notes) for app in apps.apps)
    agent, account_id = subscription
    own = methods_rules.choice_of(methods, agent, account_id)
    default_name = t.app_name_in(apps, methods_rules.resolve(apps, methods.default_id))
    inherit = _plain_row(INHERIT_ROW_ID, t.method_default(default_name), own is None)
    listed = tuple(_app_row(apps, app, app.id == own, t, installing, notes) for app in apps.apps)
    gone = (_plain_row(own, own, True),) if own is not None and methods_rules.find(apps, own) is None else ()
    return (inherit, *listed, *gone)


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
    """A subscription's key in the select: the agent's code and its id (`claude:work`)."""
    return agents.code(agent) + ":" + account_id


def parse_key(value: str) -> tuple[AgentKind, str] | None:
    """The subscription a select value names; None for "All subscriptions" or anything else."""
    colon = value.find(":")
    if colon <= 0 or colon == len(value) - 1:
        return None
    agent = agents.parse(value[:colon])
    return (agent, value[colon + 1 :]) if agent is not None else None


def option_text(app: LaunchApp, t: Texts) -> str:
    """An app in a menu or a select: its name, and "(plugin needed)" for an IDE that lacks the plugin."""
    if methods_rules.is_ide(app) and app.helper == LaunchHelperState.MISSING:
        return t.format_with(t.method_plugin_needed, t.app_name(app))
    return t.app_name(app)


def _app_row(
    apps: LaunchAppsSnapshot,
    app: LaunchApp,
    is_checked: bool,
    t: Texts,
    installing: Set[str],
    notes: Mapping[str, str],
) -> LaunchMethodRow:
    """An app's row: its tag, version and path (the tooltip), its plugin's state, "Install Plugin", or that the IDE
    needs a restart to load the plugin just installed."""
    tag = t.method_system_tag if app.id == apps.system_id else ""
    version = app.version or ""
    is_installing = app.id in installing
    if is_installing:
        install_text = t.installing_plugin
    else:
        install_text = t.update_plugin if app.helper == LaunchHelperState.OUTDATED else t.install_plugin
    restart = app.restart_pending is True
    return LaunchMethodRow(
        id=app.id,
        app=app,
        name=t.app_name(app),
        tag=tag,
        version=version,
        detail=" · ".join(part for part in (tag, version, app.path) if part),
        is_default=is_checked,
        is_none=False,
        helper_text=t.helper_state_text(app.helper),
        show_install=methods_rules.is_ide(app)
        and app.helper in (LaunchHelperState.MISSING, LaunchHelperState.OUTDATED),
        install_text=install_text,
        is_installing=is_installing,
        note=notes.get(app.id, ""),
        restart_text=t.restart_needed if restart else "",
        restart_tip=t.format_with(t.plugin_restart_note, t.app_name(app)) if restart else "",
    )


def _plain_row(row_id: str, name: str, is_checked: bool) -> LaunchMethodRow:
    """ "Default (…)", or a chosen app this computer lacks: a name only, in the secondary colour."""
    return LaunchMethodRow(
        id=row_id,
        app=None,
        name=name,
        tag="",
        version="",
        detail="",
        is_default=is_checked,
        is_none=True,
        helper_text="",
        show_install=False,
        install_text="",
        is_installing=False,
        note="",
    )
