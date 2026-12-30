"""The settings window's view model, laid out like an IDE's (UI/Components/Settings/ViewModels/SettingsViewModel.cs).

A search and the tree of sections and pages on the left (settings_tree: appearance and behavior with the language, the
tiles and the system settings; agents with subscriptions, versions and configurations; launch with the folder and the
terminal; the history; keyboard shortcuts where the platform has them), the selected page on the right under its
breadcrumbs and back / forward buttons, OK / Cancel / Apply at the bottom: choices are drafted until OK or Apply.
Shown in a window of its own or, narrower, in place of the card's content (tabs instead of the tree). The parts are
mixins (vm_*.py) over vm_base.SettingsBase. It must be made and used on the running asyncio loop.

What the view binds, by page: properties (each change is announced by `changed` under the property's own name) and
the methods its controls call. Rows are values with no methods: a row's control calls the method named on its class
with the row's key (rows.py). Every page reads `t` (the Texts) for its labels.

Window: `query` (two-way), `has_results`, `has_no_results`, `highlight` (SettingsHighlight: which sections a search
marks), `nav` (SettingsNavItem rows of the tree: select_page(page), tap_chevron(page)), `tabs` (the card's tabs),
`section_crumb`, `has_section_crumb`, `page_crumb` (SettingsCrumb: select_page(page)), `can_go_back`,
`can_go_forward`, `can_apply`, `can_save`; go_back(), go_forward(), ok(), apply_draft() (Apply), close() (Cancel,
Esc, ×). Which page shows: `is_group_page` (a section's page: `links`, SettingsNavItem), `is_language_page`,
`is_tiles_page`, `is_system_page`, `is_subscriptions_page`, `is_versions_page`, `is_configurations_page`,
`is_mcp_page`, `is_method_page`, `is_folders_page`, `is_terminal_page`, `is_terminal_app_page`, `is_history_page`,
`is_shortcuts_page`. Esc: cancel_editing() first.

Language: `language_options` (SelectOption[Language]), `selected_language`; choose_language(language).

Tiles: `view_options`, `selected_view`, `tile_view_tip` (choose_view(view)), `tile_rows` (TileSettingsRow:
toggle_tile(id), select_tile_row(id)), `has_tile_rows`, `has_no_tile_rows`, `tile_swatches` (TileSwatch:
choose_tile_color(color)), `tile_background_label`, `has_selected_tile_row`, `can_show_all_tiles`; show_all_tiles().

System: `data_folder`; open_data_folder().

Machines (shown on Subscriptions and Installations once a server is stored): `has_servers`, `machine_options`
(SelectOption[str]: machine ids, "local" first as "This computer (host)"). Settings › Machines: `is_machines_page`,
`machines` (presentation.machines.machines_view_model.MachinesViewModel). The controller calls show_machines(machines),
show_folders(folders), show_folder(machine_id, local_folder) and show_page(page, machine_id).

Subscriptions: `selected_subscriptions_machine` (a machine id), `subscriptions_machine_note`,
`has_subscriptions_machine_note`; choose_subscriptions_machine(id). Browser profile of the selected subscription of this
computer (docs/chrome-profiles/PLAN.md): `show_browser`, `browser_options` (SelectOption[str]: `browser/folder`, "" for
none), `selected_browser_option`, `browser_help`, `has_no_browsers`, `can_open_browser`, `can_create_browser_profile`;
choose_browser_profile(key), open_browser(), new_browser_profile(). `agent_type_options` (SelectOption[AgentKind]),
`selected_agent_type`, `rows` (SubscriptionRow, id = the subscription key, `machine/id` on a server:
choose_default(id), select_row(id), open_subscription(id)), `has_rows`, `has_no_rows`, `empty_text`, `add_tip`,
`can_remove_row`, `can_edit_row`; choose_agent_type(agent), add_row() (the Add subscription window), remove_row(),
edit_row() (the subscription's sheet).

Sheets (docs/settings-sheets/PLAN.md): `sheet` (a SheetViewModel over the window, or None) and `has_sheet`; the
subscription's, the sync's, the copy's, a configuration's, an install's, a switch's, an uninstall's, the memory
import's, a server's update and a folder's patterns. A page's form opens in one; the settings closing close it.

Versions: `selected_version_machine`, `versions_machine_note`, `has_versions_machine_note`, `installs_field_text`;
choose_version_machine(id). `version_agent_options`, `selected_version_agent`, `install_rows` (InstallRow:
choose_install(executable),
select_install(executable)), `has_no_install_rows`, `target_version_options` (SelectOption[str]),
`selected_target_version`, `install_method_options` (SelectOption[InstallMethod]), `selected_install_method`,
`versions_view` (VersionsPageView: has_installs, feed_status, has_feed_status, is_feed_error, can_switch,
switch_help, has_switch_help, show_still_updating, freeze_checked, can_freeze, freeze_help, freeze_places,
updates_note, has_updates_note, drift_text, has_drift, switch_back_text, keep_text, can_switch_back, can_install,
install_help, has_install_help, can_uninstall, uninstall_help, has_uninstall_help), `can_open_install`,
`can_open_install_actions`; choose_version_agent(agent), choose_target_version(version), choose_install_method(method),
open_install(), open_switch(), open_uninstall() (their sheets, which run install_agent() and the switch or the removal),
rescan(), toggle_freeze(), switch_back(), keep_version().

Configurations: `launch_agent_options`, `selected_launch_agent`, `config_rows` (LaunchConfigRow: choose_config(id),
select_config(id)), `can_remove_config`, `can_edit_config`; add_config() and edit_config(id) open the configuration's
sheet, whose start picks among `new_config_options` (SelectOption[str]: add_config_from(value)); the sheet edits
`config_name` (two-way), `flag_rows` (FlagRowEditor: `flag` and `value` two-way, `is_custom`,
`is_known`, `is_switch`, `is_choice`, `is_text`, `is_dangerous`, `help`, `tip`, `choices`, `selected_choice`,
`is_selected`; choose_value(choice), select()), `has_flag_rows`, `flag_options` (add_flag(value)), `can_remove_flag`,
`env_rows` (EnvRowEditor: `name` and `value` two-way, `is_known`, `is_custom`, `help`, `is_selected`; select()),
`has_env_rows`, `env_options` (add_variable(value)), `can_remove_variable`, `config_preview`, `config_problems`,
`has_config_problems`, `config_scope_options`, `selected_config_scope` (choose_config_scope(id)),
`config_choice_column`, `config_table_help`, `tray_variable_rows` (TrayVariableRow); choose_launch_agent(agent),
remove_config(), copy_config(), remove_flag(), move_flag_up(), move_flag_down(), remove_variable().

Method: `method_scope_options` (SelectOption[str]: "All subscriptions", then each subscription's key),
`selected_method_scope`, `method_rows` (LaunchMethodRow: choose_method(id), install_helper(id)),
`method_choice_column`, `method_table_help`, `method_notes`, `has_method_notes`, `is_searching_apps`,
`method_blocked_by`, `is_method_blocked`, `method_blocked_text`, `stop_options`, `selected_stop`,
`launch_apps` (and `launch_apps_changed`); choose_method_scope(scope), choose_stop_action(action),
show_methods_of(agent, id) (a tile's "Edit launch methods…"), show_launch_apps(apps) (the controller's answer).

Folders: `folder_pinned`, `folder_last_used`, `last_folder_text`, `pinned_folder_text`; use_last_folder(),
pin_folder(), choose_folder().

Terminal (Windows): `terminal_new_window`, `terminal_new_tab`; new_window(), new_tab(). Terminal app (Linux):
`terminal_app_text` (two-way), `terminal_app_hint`.

History: `history_rows` (HistoryFolderRow: toggle_folder_pin(folder), toggle_folder_shown(folder)),
`has_history_rows`, `has_no_history_rows`; add_history_folder().

Shortcuts: `shortcut_rows` (ShortcutRow: toggle_shortcut_group(group), select_shortcut(action), record(action)),
`has_no_shortcut_rows`, `shortcut_filter` (two-way), `is_finding_shortcut`, `can_edit_shortcut`,
`can_remove_shortcut`; expand_all_shortcuts(), collapse_all_shortcuts(), edit_shortcut(), remove_shortcut(),
find_shortcut().

The card and the controller call apply(), closed(), show_page(), cancel_editing(), set_taken(),
set_known_folders(), show_machines(), show_folders() and show_folder() (presentation.card.settings_port.CardSettings).
"""

from __future__ import annotations

import dataclasses
import logging
from collections.abc import Awaitable, Callable, Sequence

from agents_toolkit.domain import draft as drafts
from agents_toolkit.domain import version_choices
from agents_toolkit.domain.config import ALL_LANGUAGES, default_folder
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.card.settings_port import PublishedState
from agents_toolkit.presentation.settings import configurations_page
from agents_toolkit.presentation.settings.page_ids import TerminalSetting
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_base import NO_SERVER_VERSIONS
from agents_toolkit.presentation.settings.vm_browsers import BrowsersPart
from agents_toolkit.presentation.settings.vm_config_commands import ConfigCommandsPart
from agents_toolkit.presentation.settings.vm_history import HistoryPart
from agents_toolkit.presentation.settings.vm_hotkeys import NO_PROBLEMS, HotkeysPart
from agents_toolkit.presentation.settings.vm_launch_folders import LaunchFoldersPart
from agents_toolkit.presentation.settings.vm_machines import MachinesPart
from agents_toolkit.presentation.settings.vm_master import MasterPart
from agents_toolkit.presentation.settings.vm_mcp import McpPart
from agents_toolkit.presentation.settings.vm_memory import MemoryPart
from agents_toolkit.presentation.settings.vm_methods import MethodsPart
from agents_toolkit.presentation.settings.vm_navigation import NavigationPart
from agents_toolkit.presentation.settings.vm_shared_memory import SharedMemoryPart
from agents_toolkit.presentation.settings.vm_sheets import SheetsPart
from agents_toolkit.presentation.settings.vm_subscriptions import SubscriptionsPart
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.settings.vm_tiles import TilesPart
from agents_toolkit.presentation.settings.vm_toolkit import ToolkitPart
from agents_toolkit.presentation.settings.vm_version_sheets import VersionSheetsPart
from agents_toolkit.presentation.shell.actions import SettingsActions
from agents_toolkit.presentation.texts import Texts, texts_for
from agents_toolkit.protocol.models import FolderPin, Language, SessionsSnapshot, SettingsDraft, TerminalTarget

_log = logging.getLogger(__name__)


class SettingsViewModel(
    NavigationPart,
    SubscriptionsPart,
    MasterPart,
    SharedMemoryPart,
    BrowsersPart,
    TilesPart,
    HistoryPart,
    LaunchFoldersPart,
    HotkeysPart,
    VersionSheetsPart,
    ConfigCommandsPart,
    MethodsPart,
    MachinesPart,
    MemoryPart,
    ToolkitPart,
    McpPart,
    SheetsPart,
):
    def __init__(
        self,
        actions: SettingsActions,
        texts: Texts,
        terminal: TerminalSetting,
        show_hotkeys: bool,
        close: Callable[[], None],
    ) -> None:
        """`terminal`: the terminal page the platform has (Windows Terminal, a Linux emulator), if any;
        `show_hotkeys`: the keyboard shortcuts page (where the platform has global shortcuts); `close`: closes the
        settings (in the card or their window), closed() follows."""
        super().__init__(actions, texts, terminal, show_hotkeys, close)
        self._folder_pinned = False
        self._last_folder_text = ""
        self._pinned_folder_text = ""
        self._language = Language.EN
        self._terminal = TerminalTarget.NEW_WINDOW
        self._terminal_app_text = ""
        self._automatic_terminal: str | None = None
        self._finding_terminal = False
        self._language_options = tuple(
            SelectOption(language, texts_for(language).language_name) for language in ALL_LANGUAGES
        )
        self._init_sheets()
        self._init_navigation()
        self._init_subscriptions()
        self._init_master()
        self._init_browsers()
        self._init_tiles()
        self._init_history()
        self._init_launch_folders()
        self._init_hotkeys()
        self._init_versions()
        self._init_configurations()
        self._init_methods()
        self._init_machines()
        self._init_memory()
        self._init_toolkit()
        self._init_mcp()
        self._memory_model.open_sheet = self._open_sheet
        self._machines_model.open_sheet = self._open_sheet
        self._update_search()

    @property
    def folder_pinned(self) -> bool:
        """A folder is pinned ("Always this folder" checked), else "Last used" is."""
        return self._folder_pinned

    @property
    def folder_last_used(self) -> bool:
        return not self._folder_pinned

    @property
    def last_folder_text(self) -> str:
        """Where "Last used" starts agents now: the last folder, else home."""
        return self._last_folder_text

    @property
    def pinned_folder_text(self) -> str:
        """The pinned folder, or the one "Always this folder" would pin (the current default)."""
        return self._pinned_folder_text

    @property
    def language_options(self) -> tuple[SelectOption[Language], ...]:
        """The languages, each named in itself."""
        return self._language_options

    @property
    def selected_language(self) -> Language:
        return self._language

    @property
    def terminal_new_window(self) -> bool:
        return self._terminal == TerminalTarget.NEW_WINDOW

    @property
    def terminal_new_tab(self) -> bool:
        return self._terminal == TerminalTarget.NEW_TAB

    @property
    def terminal_app_text(self) -> str:
        """Linux: the terminal emulator as typed (drafted as typed); empty picks one automatically."""
        return self._terminal_app_text

    @terminal_app_text.setter
    def terminal_app_text(self, value: str) -> None:
        if self._set("terminal_app_text", value):
            self._change(self._with_draft(terminal_app=drafts.terminal_app_choice(value)))

    @property
    def terminal_app_hint(self) -> str:
        """The empty terminal field's hint: the terminal an empty field picks now (asked once per opening; empty until
        the backend answers)."""
        if not self._has_terminal_app:
            return ""
        if self._automatic_terminal is not None:
            return self._t.automatic_terminal(self._automatic_terminal)
        if not self._finding_terminal:
            start(self._find_automatic_terminal_async(), _log, "finding the automatic terminal")
        return ""

    def apply(self, state: PublishedState, tiles: Sequence[AccountRow], scan: SessionsSnapshot) -> None:
        """Shows the current settings: called on every refresh and every settings change. `tiles`: every subscription
        of every machine (hidden tiles too: this computer's, then each server's; each page takes the ones it lists);
        `scan`: the card's last scan, the agents installed and signed in on each machine."""
        self._state = state
        self._config = state.config
        self._tiles = tuple(tiles)
        self._scan = scan
        self._installed = tuple(scan.installed)
        self._signed_in = tuple(scan.signed_in)
        texts = texts_for(state.config.language)
        if texts is not self._t:
            # A sheet is worded in the language it opened in: it closes, as Cancel would close it.
            self._close_sheet()
            self._machines_model.show_texts(texts)
            self._show_master_texts()
            self._show_memory_texts(texts)
            self._show_toolkit_texts(texts)
        self._set("t", texts)
        self._set("data_folder", state.info.data_dir)
        self._narrow(state.config)
        self._show_settings()
        if self.is_versions_page:
            self._refresh_versions(False)
        if self.is_method_page:
            self._refresh_launch_apps(False)

    def closed(self) -> None:
        """The settings closed: a recording in progress stops; the draft, edits, problems, the history and the search
        are forgotten (the selected page stays for the next opening)."""
        self._stop_recording()
        self._problems = NO_PROBLEMS
        self._draft = drafts.NONE
        self._applying = drafts.NONE
        self._server_versions = NO_SERVER_VERSIONS
        self._selected_row_key = None
        self._selected_tile_id = None
        self._added_folders = ()
        self._selected_shortcut = None
        self._found_shortcut = None
        self._shortcut_filter = ""
        self.changed("shortcut_filter")
        self.cancel_editing()
        self._forget_history()
        self._forget_version_picks()
        self._forget_methods()
        self._forget_mcp()
        self._config_scope = configurations_page.ALL_SCOPE
        self._forget_browsers()
        self._automatic_terminal = None
        self.query = ""
        self._show_settings()

    def use_last_folder(self) -> None:
        self._change(self._with_draft(folder=FolderPin(folder=None)))

    def pin_folder(self) -> None:
        self._change(self._with_draft(folder=FolderPin(folder=self._pinned_folder_text)))

    def choose_folder(self) -> None:
        """ "Choose folder…": the picked folder is pinned, drafted."""
        start(self._choose_folder_async(), _log, "choosing the default folder")

    def choose_language(self, language: Language) -> None:
        self._change(self._with_draft(language=language))

    def open_data_folder(self) -> None:
        self._actions.open_data_folder()

    def new_window(self) -> None:
        self._change(self._with_draft(terminal=TerminalTarget.NEW_WINDOW))

    def new_tab(self) -> None:
        self._change(self._with_draft(terminal=TerminalTarget.NEW_TAB))

    def ok(self) -> None:
        """Saves the draft and closes; nothing while a chosen IDE lacks the plugin."""
        if not self.can_save:
            return
        self.apply_draft()
        self._close()

    def apply_draft(self) -> None:
        """Apply (and OK): a recording in progress stops, then the draft is saved. The pages keep showing it until the
        saved settings arrive with it, so the old value does not flash back in between; a refused save leaves it
        drafted, Apply on again."""
        if not self.can_save:
            return
        self._stop_recording()
        pending = self._draft
        servers = self._server_versions
        # The version choices are not kept: they are read back from the agents' files below.
        self._draft = dataclasses.replace(pending, versions=None)
        self._applying = self._draft
        self._server_versions = NO_SERVER_VERSIONS
        if not drafts.is_empty(pending):
            saving = self._actions.apply_settings(pending)
            start(self._settle_saving_async(saving, self._applying), _log, "saving the settings")
        # A server's choices are its own settings: written there, each with the call that changes it.
        for machine_id, choices in servers.items():
            start(self._apply_server_versions_async(machine_id, choices), _log, "applying a server's version choices")
        versions = pending.versions
        if versions is not None and len(version_choices.freezes_of(versions)) > 0:
            # Shown as applied at once; read back from the agents' files once written.
            start(self._apply_freezes_async(versions), _log, "applying the update freezes")
        elif versions is not None:
            self._rescan_versions_now()
        self._show_settings()

    def close(self) -> None:
        """Closes without saving the draft: Cancel, the card's ×, Esc, the window's close button."""
        self._close()

    async def _settle_saving_async(self, saving: Awaitable[bool], sent: SettingsDraft) -> None:
        """The save of `sent` answered: a refusal (told by the shell) turns Apply on again; a success narrows the draft
        by what the settings already hold. Nothing when another Apply or the settings closing came first."""
        saved = await saving
        if self._applying != sent:
            return
        if not saved:
            self._applying = drafts.NONE
        elif self._config is not None:
            self._narrow(self._config)
        self._show_settings()

    async def _choose_folder_async(self) -> None:
        folder = await self._actions.pick_folder()
        if folder is not None:
            self._change(self._with_draft(folder=FolderPin(folder=folder)))

    async def _find_automatic_terminal_async(self) -> None:
        """Asks the backend which terminal an empty field picks, then shows it in the hint."""
        self._finding_terminal = True
        try:
            self._automatic_terminal = await self._actions.automatic_terminal()
        finally:
            self._finding_terminal = False
        self.changed("terminal_app_hint")

    def _show_settings(self) -> None:
        """What the pages show: the saved settings with the draft over them."""
        config = self._config
        if config is not None:
            folder = self._draft.folder
            pinned = folder.folder if folder is not None else config.pinned_folder
            if self._set("folder_pinned", pinned is not None):
                self.changed("folder_last_used")
            self._set("last_folder_text", config.last_folder if config.last_folder is not None else config.home)
            self._set("pinned_folder_text", pinned if pinned is not None else default_folder(config))
            language = self._draft.language if self._draft.language is not None else config.language
            if self._language != language:
                self._language = language
                self.changed("selected_language")
            terminal = self._draft.terminal if self._draft.terminal is not None else config.terminal
            if self._terminal != terminal:
                self._terminal = terminal
                self.changed("terminal_new_window", "terminal_new_tab")
            app = self._draft.terminal_app
            self._show_terminal_app(app.app if app is not None else config.terminal_app)
        self._show_methods()
        self._show_mcp()
        self.changed("can_apply", "can_save")
        self._update_search()

    def _show_terminal_app(self, app: str | None) -> None:
        """The terminal field follows the saved or drafted value, but not while it only differs from it in what typing
        leaves (spaces around the name): rewriting it then would move the caret."""
        if drafts.terminal_app_choice(self._terminal_app_text).app != app:
            self._terminal_app_text = app if app is not None else ""
            self.changed("terminal_app_text")
        self.changed("terminal_app_hint")
