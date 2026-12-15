"""The rows of the settings' trees and tables (UI/Components/Settings/ViewModels/Rows/*.cs).

C#'s rows carry the commands their controls run, bound with the row's key as the parameter; here a row is data only
and the view calls the view model's method with that key (named on each row). Rows are values: a table's tuple is
replaced only when a row changed, so rows under the pointer are not rebuilt for nothing.
"""

from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime

from agents_tray.presentation.settings.editors import RenameEditor
from agents_tray.presentation.settings.models import ShortcutGroup
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import AgentKind, HotkeyAction, LaunchApp, TileColor, TileMode


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsNavItem:
    """A node of the settings' tree, a tab (card) or a link on a section's page: its title and place in the tree.

    A tap on the title: select_page(page); a tap on the chevron cell: tap_chevron(page) (opens or closes a section,
    selects a page)."""

    page: SettingsPageId
    title: str
    depth: int
    is_group: bool
    is_expanded: bool
    is_selected: bool

    @property
    def is_top_level(self) -> bool:
        return self.depth == 0


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsCrumb:
    """A breadcrumb over the page: the section above it (a tap: select_page(page)) or the page itself."""

    page: SettingsPageId
    title: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SubscriptionRow:
    """A row of the agents table: a subscription or login of the selected agent type with its name and plan, the radio
    for the default (choose_default(id)), the selection the toolbar acts on (select_row(id)), or the inline editor while
    it is renamed (a double click: start_rename(id)). Only the row being renamed holds the editor."""

    id: str
    name: str
    plan: str
    is_default: bool
    is_selected: bool
    is_match: bool
    is_editing: bool
    editor: RenameEditor | None
    t: Texts
    is_master: bool = False

    @property
    def is_shown(self) -> bool:
        return not self.is_editing

    @property
    def master_text(self) -> str:
        """The master's mark after the name; "" for the others."""
        return self.t.master_badge if self.is_master else ""


@dataclass(frozen=True, slots=True, kw_only=True)
class TileSettingsRow:
    """A row of the tiles table: shown or hidden (check box: toggle_tile(id)), the agent's mark and the name, the
    agent, the background; a tap selects it (select_tile_row(id))."""

    id: str
    name: str
    agent: AgentKind
    agent_name: str
    is_shown: bool
    color: TileColor
    is_selected: bool
    is_match: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class TileSwatch:
    """A background to pick for the selected row (choose_tile_color(color)); the row's current one is ringed."""

    color: TileColor
    name: str
    is_checked: bool

    @property
    def is_none(self) -> bool:
        return self.color == TileColor.NONE


@dataclass(frozen=True, slots=True, kw_only=True)
class ViewOption:
    """A choice of how the card shows the subscriptions (choose_view(mode)): by their number (`mode` None) or one
    view."""

    mode: TileMode | None
    text: str
    detail: str
    is_checked: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class HistoryFolderRow:
    """A row of the history's project folders: pinned (its tab first; toggle_folder_pin(folder)), shown (unticked =
    hidden from the history; toggle_folder_shown(folder)), the folder."""

    folder: str
    is_pinned: bool
    is_shown: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchFolderRow:
    """A row of Settings › Launch › Folders: shown in "New agent in" (unticked = hidden; toggle_launch_folder(folder)),
    the folder, when an agent last started there as far as the tray knows ("—" when it does not). The default folder is
    always shown."""

    folder: str
    is_default: bool
    is_shown: bool
    last_used: datetime | None
    last_used_text: str

    @property
    def can_hide(self) -> bool:
        return not self.is_default


@dataclass(frozen=True, slots=True, kw_only=True)
class InstallRow:
    """A row of the versions table: the radio picks the tray's install (choose_install(executable)), a tap selects it
    for a switch (select_install(executable))."""

    executable: str
    method: str
    version: str
    is_tray: bool
    is_on_path: bool
    is_selected: bool
    on_path_text: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchConfigRow:
    """A row of the configurations table: the "none" row or a configuration, with the default's radio
    (choose_config(id)) and the selection (select_config(id))."""

    id: str | None
    name: str
    arguments: str
    is_default: bool
    is_selected: bool

    @property
    def is_none(self) -> bool:
        return self.id is None

    @property
    def key(self) -> str:
        """The row's domain key for the test engine (`config:<key>`): the configuration's id, `none` for "No
        configuration"."""
        return self.id if self.id is not None else "none"


@dataclass(frozen=True, slots=True, kw_only=True)
class SubscriptionConfigRow:
    """A subscription of the agent and the configuration it starts with: a select whose options carry the
    subscription's id (choose_subscription_config(option.value))."""

    id: str
    name: str
    options: tuple[SelectOption[str], ...]
    selected: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchMethodRow:
    """A row of the Method page's table: a launch method of the subscription picked above (or the default one of all
    of them), its radio (choose_method(id)), icon, name, version and plugin ("Install Plugin": install_helper(id));
    for a subscription also "Default (…)" first, which follows the default, and a chosen app this computer lacks,
    under its code.

    `id`: the app's code, or methods_page.INHERIT_ROW_ID for "Default (…)"; `app`: None for "Default (…)" and for a
    chosen app this computer lacks; `tag`: "system" next to the system's terminal; `detail`: the tag, version and path
    joined (the row's tooltip); `is_default`: checked, the method the picked subscription (or all of them) starts in;
    `is_none`: "Default (…)" or an app that is gone (the name in the secondary colour); `helper_text`: the plugin's
    state ("" for a terminal); `note`: what the last install said ("restart Rider", or why it failed); `restart_text`
    and `restart_tip`: "Restart needed" and "Restart Rider to load the plugin." while the IDE has not loaded the plugin
    just installed, "" otherwise."""

    id: str
    app: LaunchApp | None
    name: str
    tag: str
    version: str
    detail: str
    is_default: bool
    is_none: bool
    helper_text: str
    show_install: bool
    install_text: str
    is_installing: bool
    note: str
    restart_text: str = ""
    restart_tip: str = ""

    @property
    def has_tag(self) -> bool:
        return bool(self.tag)

    @property
    def show_restart(self) -> bool:
        """The IDE has not loaded the plugin just installed: a yellow sign and "Restart needed" in its plugin cell."""
        return bool(self.restart_tip) and not self.show_install

    @property
    def has_helper_text(self) -> bool:
        """The plugin's state stands where "Install Plugin" would: an IDE that has the current plugin (and has loaded
        it)."""
        return bool(self.helper_text) and not self.show_install and not self.show_restart

    @property
    def needs_no_plugin(self) -> bool:
        """A terminal (or "Default (…)") needs no plugin: its plugin cell shows a dash."""
        return not self.helper_text and not self.show_install

    @property
    def has_note(self) -> bool:
        return bool(self.note)

    @property
    def can_install(self) -> bool:
        return self.show_install and not self.is_installing


@dataclass(frozen=True, slots=True, kw_only=True)
class TrayVariableRow:
    """A variable the tray sets in the agent's process, shown read-only: what it is for, and that it lasts only the
    session."""

    name: str
    value: str
    help: str
    tag: str


@dataclass(frozen=True, slots=True, kw_only=True)
class TelemetryRow:
    """One of the agent's telemetry switches at the bottom of the configurations page: ticked = turned off at launch
    (the default), with what the tray passes for it."""

    id: str
    label: str
    setting: str
    is_off: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class ShortcutRow:
    """A row of the keymap tree: a folder (chevron, folder icon, name; toggle_shortcut_group(group)) or an action (its
    name, its keys as a key cap, "Not set", or "Press keys…" while recording, and a problem under it when there is
    one; a click: select_shortcut(action), a double click or ✎: record(action))."""

    group: ShortcutGroup
    action: HotkeyAction | None
    title: str
    keys: str
    is_set: bool
    is_recording: bool
    problem: str | None
    is_match: bool
    is_selected: bool
    is_expanded: bool

    @property
    def is_group(self) -> bool:
        return self.action is None

    @property
    def is_action(self) -> bool:
        return self.action is not None

    @property
    def has_problem(self) -> bool:
        return self.problem is not None

    @property
    def show_keys(self) -> bool:
        return self.is_action and (self.is_set or self.is_recording)

    @property
    def show_not_set(self) -> bool:
        return self.is_action and not self.is_set and not self.is_recording
