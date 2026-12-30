"""What the parts of the settings' view model share: their state, the draft and the search
(UI/Components/Settings/ViewModels/SettingsViewModel.cs: its fields; SettingsViewModel.Draft.cs,
SettingsViewModel.Search.cs).

C#'s SettingsViewModel is one class in partial files; here each part is a mixin over `SettingsBase`, combined by
view_model.SettingsViewModel. A part calls another through the hooks declared at the bottom, which that part defines.

The draft, like an IDE's: choices (language, default subscription, folder, terminal, shortcuts…) wait in a
SettingsDraft until Apply or OK saves them all at once; Cancel and closing drop them. The pages show the saved settings
with the draft over them. The search keeps only the pages with a hit and the sections above them, moves to the first
hit when the selected page has none, and marks the hits on the page.
"""

from __future__ import annotations

import dataclasses
from collections.abc import Callable, Mapping
from types import MappingProxyType

from agents_toolkit.domain import draft as drafts
from agents_toolkit.domain import hotkeys as hotkey_rules
from agents_toolkit.domain import sessions
from agents_toolkit.domain.text import trim
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.card.settings_port import PublishedState
from agents_toolkit.presentation.settings import settings_search, settings_tree
from agents_toolkit.presentation.settings.models import NO_MATCH, SettingsHighlight, SettingsMatch, highlight_from
from agents_toolkit.presentation.settings.page_ids import SettingsPageId, TerminalSetting
from agents_toolkit.presentation.settings.vm_support import NotifyingModel
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.shell.actions import SettingsActions
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    AgentKind,
    AppConfig,
    Hotkeys,
    LaunchApp,
    Machine,
    SessionsSnapshot,
    SettingsDraft,
    VersionChoices,
)

AGENT_ORDER: tuple[AgentKind, ...] = (AgentKind.CLAUDE, AgentKind.CODEX, AgentKind.ANTIGRAVITY)
"""The agents in the order the pages offer them (C#: AgentOrder)."""

NO_SERVER_VERSIONS: Mapping[str, VersionChoices] = MappingProxyType({})


class SettingsBase(NotifyingModel):
    def __init__(
        self,
        actions: SettingsActions,
        texts: Texts,
        terminal: TerminalSetting,
        show_hotkeys: bool,
        close: Callable[[], None],
    ) -> None:
        super().__init__()
        self._actions = actions
        self._close = close
        self._t = texts
        self._nodes = settings_tree.nodes_for(terminal, show_hotkeys)
        self._has_terminal_app = terminal == TerminalSetting.EMULATOR
        self._selected_page = settings_tree.first_page(self._nodes)
        self._config: AppConfig | None = None
        self._state: PublishedState | None = None
        self._scan: SessionsSnapshot | None = None
        self._draft: SettingsDraft = drafts.NONE
        self._applying: SettingsDraft = drafts.NONE
        """The draft Apply sent: the pages keep showing it until the saved settings arrive with it (no flash of the
        old value in between); Apply stays off while nothing else is drafted."""
        self._server_versions: Mapping[str, VersionChoices] = NO_SERVER_VERSIONS
        """A server's drafted version choices by its id (this computer's are in the draft), saved by OK or Apply."""
        self._all_machines: tuple[Machine, ...] = ()
        self._servers: tuple[Machine, ...] = ()
        self._tiles: tuple[AccountRow, ...] = ()
        """Every subscription of every machine (hidden tiles too): this computer's, then each server's."""
        self._installed: tuple[AgentKind, ...] = ()
        self._signed_in: tuple[AgentKind, ...] = ()
        self._data_folder = ""
        self._query = ""
        self._match: SettingsMatch = NO_MATCH
        self._highlight: SettingsHighlight = highlight_from(frozenset())

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def data_folder(self) -> str:
        return self._data_folder

    @property
    def selected_page(self) -> SettingsPageId:
        return self._selected_page

    # The draft.

    @property
    def can_apply(self) -> bool:
        """Something is drafted (here or a server's version choices) and nothing blocks saving it: Apply is enabled."""
        drafted = not drafts.is_empty(self._draft) and self._draft != self._applying
        return (drafted or len(self._server_versions) > 0) and self.can_save

    @property
    def can_save(self) -> bool:
        """Nothing blocks saving the draft (a chosen IDE without the tray's plugin does): OK is enabled."""
        return self._blocking_app is None

    @property
    def _saved_default_id(self) -> str | None:
        """The default tile's subscription key as saved (the card marks it); the draft's choice is compared with it."""
        return next((tile.key for tile in self._tiles if tile.is_default), None)

    @property
    def _shown_default_id(self) -> str | None:
        """The default tile the pages show: the drafted one, else the saved one."""
        return self._draft.default.id if self._draft.default is not None else self._saved_default_id

    @property
    def _shown_hotkeys(self) -> Hotkeys:
        """The shortcuts the page shows: the drafted set, else the saved one."""
        if self._draft.hotkeys is not None:
            return self._draft.hotkeys
        return self._config.hotkeys if self._config is not None else hotkey_rules.NONE

    def _change(self, change: Callable[[SettingsDraft], SettingsDraft]) -> None:
        """A choice on a page: goes into the draft (a change back to the saved value leaves it)."""
        changed = change(self._draft)
        config = self._config
        self._draft = drafts.against(changed, config, self._saved_default_id) if config is not None else changed
        self._show_settings()

    def _narrow(self, config: AppConfig) -> None:
        """The saved settings arrived: what they already hold leaves the draft and the draft being saved."""
        self._draft = drafts.against(self._draft, config, self._saved_default_id)
        self._applying = drafts.against(self._applying, config, self._saved_default_id)

    def _installed_on(self, machine_id: str) -> tuple[AgentKind, ...]:
        """The agents a server has, as the card's last scan found them; none before a scan."""
        return sessions.installed_on(self._scan, machine_id) if self._scan is not None else ()

    def _signed_in_on(self, machine_id: str) -> tuple[AgentKind, ...]:
        return sessions.signed_in_on(self._scan, machine_id) if self._scan is not None else ()

    def _tile(self, key: str) -> AccountRow | None:
        """A subscription by its key (its id on this computer, `machine/id` on a server)."""
        return next((tile for tile in self._tiles if tile.key == key), None)

    # The search.

    @property
    def query(self) -> str:
        """The search box; filters on every change."""
        return self._query

    @query.setter
    def query(self, value: str) -> None:
        if self._set("query", value):
            self._update_search()

    @property
    def has_results(self) -> bool:
        """The search left at least one page."""
        return len(self._match.pages) > 0

    @property
    def has_no_results(self) -> bool:
        return not self.has_results

    @property
    def highlight(self) -> SettingsHighlight:
        return self._highlight

    @property
    def _searching(self) -> bool:
        return trim(self._query) != ""

    def _update_search(self) -> None:
        """Runs the search over what the pages show now, then rebuilds the navigation and the marked rows."""
        agents = tuple((tile.key, tile.launch_name) for tile in self._tiles)
        entries = settings_search.index(self._nodes, agents, self._shown_hotkeys)
        had_results = self.has_results
        self._match = settings_search.match(self._nodes, entries, self._query)
        self._set("highlight", highlight_from(self._match.keys))
        if self._match.hits and self._selected_page not in self._match.hits:
            self._navigate(self._match.hits[0])
        if had_results != self.has_results:
            self.changed("has_results", "has_no_results")
        self._raise_pages()
        self._update_nav()
        self._update_subscriptions()
        self._update_tiles()
        self._update_history()
        self._update_launch_folders()
        self._update_versions()
        self._update_configurations()
        self._update_hotkeys()

    def _with_draft(self, **changes: object) -> Callable[[SettingsDraft], SettingsDraft]:
        """A change that sets these fields of the draft (C#: `draft with { … }`)."""
        return lambda current: dataclasses.replace(current, **changes)

    # Hooks: each is defined by the part named.

    def _show_settings(self) -> None:
        """What the pages show: the saved settings with the draft over them (view_model)."""
        raise NotImplementedError

    def _navigate(self, page: SettingsPageId) -> None:
        """Shows another page and remembers the one left for "back" (navigation)."""
        raise NotImplementedError

    def _select_page(self, page: SettingsPageId) -> None:
        """Shows a page and opens its sections (navigation)."""
        raise NotImplementedError

    def _raise_pages(self) -> None:
        raise NotImplementedError

    def _update_nav(self) -> None:
        raise NotImplementedError

    def _update_subscriptions(self) -> None:
        raise NotImplementedError

    @property
    def _selected_tile(self) -> AccountRow | None:
        """The subscription selected in the agents table, while the table shows it (subscriptions)."""
        raise NotImplementedError

    def _stop_subscription_edits(self) -> None:
        """A rename, an add or a sync in progress on the agents page stops (subscriptions)."""
        raise NotImplementedError

    @property
    def _syncing(self) -> bool:
        """The sync with the master is open (master)."""
        raise NotImplementedError

    def _cancel_sync(self) -> None:
        """The sync with the master closes (master)."""
        raise NotImplementedError

    def _raise_master(self) -> None:
        """The master's buttons and form follow the selection (master)."""
        raise NotImplementedError

    def _show_master_texts(self) -> None:
        """The language changed: the sync form's texts (master)."""
        raise NotImplementedError

    def _set_subscriptions_error(self, error: str | None) -> None:
        """What a change of the subscriptions answered: the error under the table, or None (master)."""
        raise NotImplementedError

    @property
    def _shown_subscriptions_machine(self) -> str | None:
        """The machine the Subscriptions page shows; None for this computer (subscriptions)."""
        raise NotImplementedError

    @property
    def sheet(self) -> SheetViewModel | None:
        """The sheet open over the window (sheets)."""
        raise NotImplementedError

    @property
    def has_sheet(self) -> bool:
        """A sheet is open over the window (sheets)."""
        raise NotImplementedError

    def _memory_connection_help(self, tile: AccountRow, connected: bool) -> str:
        """The memory switch's help with the switch as ticked (shared memory)."""
        raise NotImplementedError

    def _open_sheet(self, sheet: SheetViewModel) -> None:
        """Opens a sheet over the window, closing the one open (sheets)."""
        raise NotImplementedError

    def _close_sheet(self) -> None:
        """The open sheet closes as Cancel would close it (sheets)."""
        raise NotImplementedError

    def _show_memory_texts(self, texts: Texts) -> None:
        """The language changed: the Memory page's texts (memory)."""
        raise NotImplementedError

    def _read_memory(self) -> None:
        """The Memory page shows: the store's facts are read (memory)."""
        raise NotImplementedError

    def _read_toolkit(self) -> None:
        """The Toolkit page shows: the toolkit's facts are read (toolkit)."""
        raise NotImplementedError

    def _show_toolkit_rows(self) -> None:
        """The subscriptions or the machines changed: the Toolkit page's boxes (toolkit)."""
        raise NotImplementedError

    @property
    def _toolkit_marked(self) -> bool:
        """The toolkit's conflicts wait: a dot in the tree (toolkit)."""
        raise NotImplementedError

    def _update_browser(self) -> None:
        """The browser profile's select and buttons follow the selection and the draft (browsers)."""
        raise NotImplementedError

    def _refresh_browsers(self) -> None:
        """The Subscriptions page shows: the browsers are read from the backend (browsers)."""
        raise NotImplementedError

    def _update_tiles(self) -> None:
        raise NotImplementedError

    def _update_history(self) -> None:
        raise NotImplementedError

    def _update_versions(self) -> None:
        raise NotImplementedError

    def _update_launch_folders(self) -> None:
        raise NotImplementedError

    def _update_configurations(self) -> None:
        raise NotImplementedError

    def _update_hotkeys(self) -> None:
        raise NotImplementedError

    @property
    def _blocking_app(self) -> LaunchApp | None:
        """The chosen IDE that lacks the plugin while the draft changes the methods (methods)."""
        raise NotImplementedError

    def _refresh_launch_apps(self, fresh: bool) -> None:
        """The Method page shows: the apps from the backend (methods)."""
        raise NotImplementedError

    def _show_methods(self) -> None:
        raise NotImplementedError

    def _refresh_versions(self, force: bool) -> None:
        """The versions page shows or stays open: scan again and load the version list (version data)."""
        raise NotImplementedError

    def _found_or_all_agents(self) -> tuple[AgentKind, ...]:
        """The agents found, else every agent (version data)."""
        raise NotImplementedError

    def _machine_note(self, machine_id: str | None) -> str:
        """A server that is not connected: its note; "" otherwise (machines)."""
        raise NotImplementedError

    def _show_machine_options(self) -> None:
        """The machine selects' options, this computer first (machines)."""
        raise NotImplementedError

    def _machines_cancel_editing(self) -> bool:
        """Esc on the Machines page: a rename stops (machines)."""
        raise NotImplementedError

    def choose_subscriptions_machine(self, machine_id: str) -> None:
        """The Subscriptions page's machine select (subscriptions)."""
        raise NotImplementedError

    def _choose_version_machine(self, machine_id: str) -> None:
        """The Installations page shows another machine (versions)."""
        raise NotImplementedError
