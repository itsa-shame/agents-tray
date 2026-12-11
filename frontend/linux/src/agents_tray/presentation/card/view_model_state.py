"""The card view model's fields, events and the plain properties of its title strip, launch line and sessions
(UI/Components/Card/ViewModels/CardViewModel.cs, first part).

CardViewModel (card/view_model.py) is this class with the tiles (view_model_tiles.py) and the panels
(view_model_panels.py) mixed in; the parts share the fields declared here.
"""

from __future__ import annotations

from collections.abc import Mapping

from agents_tray.domain import tile_looks
from agents_tray.events import Event, Signal
from agents_tray.presentation.card.bindable import Bindable
from agents_tray.presentation.card.items import AccountItem, PageDot, RowCommands, SessionItem, TileRowItem
from agents_tray.presentation.card.settings_port import CardSettings
from agents_tray.presentation.history.items import RecentItem
from agents_tray.presentation.history.view_model import SessionSearchViewModel
from agents_tray.presentation.platform import CardDirection
from agents_tray.presentation.shell.actions import CardActions
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import FolderState, LaunchAppsSnapshot, RecentSession, TileLook, TileMode

RECENT_SESSION_COUNT = 5
"""The recent finished sessions the card lists (pins included)."""

RECENT_FOLDER_COUNT = 8
"""The recent folders the card's folder menus offer."""


class CardState(Bindable):
    # Built by CardViewModel.__init__, after the parts' methods they call exist.
    _rows: RowCommands
    _search: SessionSearchViewModel

    # The state, each value immutable and replaced whole: these class-level values are the start, and the first change
    # stores the instance's own.
    _account_name: str = ""
    _account_token: str = ""
    _accounts: tuple[AccountItem, ...] = ()
    _add_error: str | None = None
    _adding: bool = False
    _busy: bool = False
    _default_folder: str = ""
    _direction: CardDirection = CardDirection.UPWARD
    _error: str | None = None
    _folder_mappings: tuple[FolderState, ...] = ()
    _folder_pinned: bool = False
    _has_agents: bool = True
    _hidden_tile_count: int = 0
    _last_count: int | None = None
    _launch_name: str = ""
    _list_tiles: tuple[AccountItem, ...] = ()
    _looks: Mapping[str, TileLook] = tile_looks.NONE
    _new_agent_tip: str = ""
    _page_dots: tuple[PageDot, ...] = ()
    _recent: tuple[RecentItem, ...] = ()
    _recent_folders: tuple[str, ...] = ()
    _recent_sessions: tuple[RecentSession, ...] = ()
    _searching: bool = False
    _selected_key: str | None = None
    _session_count: str = ""
    _session_summary: str = ""
    _sessions: tuple[SessionItem, ...] = ()
    _settings_open: bool = False
    _tile_mode: TileMode = TileMode.ROW
    _tile_page: int = 0
    _tile_query: str = ""
    _tile_rows: tuple[TileRowItem, ...] = ()
    _view: TileMode | None = None

    def __init__(
        self,
        actions: CardActions,
        texts: Texts,
        search_in_card: bool,
        settings_in_card: bool,
        settings: CardSettings,
        show_hotkeys: bool,
        caption_fixed_on_top: bool,
    ) -> None:
        super().__init__()
        self._actions = actions
        self._t = texts
        self._search_in_card = search_in_card
        self._settings_in_card = settings_in_card
        self._settings = settings
        self._show_hotkeys = show_hotkeys
        self._caption_fixed_on_top = caption_fixed_on_top

        self.adding_changed = Signal()
        self.searching_changed = Signal()
        """The search opened (the shell reads the sessions for it) or closed."""
        self.search_shown_again = Signal()
        """ "History" while the search is already open: bring its window forward."""
        self.settings_open_changed = Signal()
        self.settings_requested = Signal()
        """The gear: the shell opens the settings, or brings their window forward."""
        self.installations_requested = Signal()
        """ "Open Installations" of a card without agents: the shell opens the settings on that page."""
        self.add_menu_requested = Signal()
        """ "+" next to the tiles: the shell asks which agent the subscription is for."""
        self.folders_menu_requested = Signal()
        """The arrow next to "New agent": the shell shows the folders as a menu (the card keeps its size)."""
        self.view_menu_requested = Signal()
        """The view button under "+": the menu of views (tiles, icons, list) with the current one checked."""
        self.tile_menu_requested = Event[str]()
        """A right click on a tile (its id): the tile's menu."""
        self.config_menu_requested = Event[str]()
        """The configuration in a tile's details was clicked: its configuration menu (the tile's id)."""
        self._launch_apps: LaunchAppsSnapshot | None = None
        self.page_turned = Event[int]()
        """The tiles turned to another page: +1 forward, -1 back (the view slides the new page in from that side)."""

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def search_in_card(self) -> bool:
        """The session search opens inside the card (where the platform has no history window)."""
        return self._search_in_card

    @property
    def settings_in_card(self) -> bool:
        """The settings open inside the card (where the platform has no settings window)."""
        return self._settings_in_card

    @property
    def show_hotkeys(self) -> bool:
        """The settings offer global shortcuts (C# handed it to the SettingsViewModel it made)."""
        return self._show_hotkeys

    @property
    def launch_apps(self) -> LaunchAppsSnapshot | None:
        """The launch methods found: each tile shows its own one's icon (set by the controller; the next apply()
        shows it)."""
        return self._launch_apps

    @launch_apps.setter
    def launch_apps(self, value: LaunchAppsSnapshot | None) -> None:
        self._launch_apps = value

    @property
    def folder_mappings(self) -> tuple[FolderState, ...]:
        """The folder mappings: a server's session row says how the files of its folder stand (set by the controller;
        the next apply() shows them)."""
        return self._folder_mappings

    @folder_mappings.setter
    def folder_mappings(self, value: tuple[FolderState, ...]) -> None:
        self._folder_mappings = value

    @property
    def search(self) -> SessionSearchViewModel:
        return self._search

    @property
    def settings(self) -> CardSettings:
        return self._settings

    @property
    def direction(self) -> CardDirection:
        """Which way the card opens from the tray icon, set before every show (the platform's card direction)."""
        return self._direction

    @direction.setter
    def direction(self, value: CardDirection) -> None:
        if self._set("direction", value):
            self.changed("opens_downward", "title_strip_at_bottom")

    @property
    def opens_downward(self) -> bool:
        """The card hangs from a tray at the top: its sections reversed, the gear first, the launch line last."""
        return self._direction == CardDirection.DOWNWARD

    @property
    def caption_fixed_on_top(self) -> bool:
        """The card's top is the window caption, which takes no clicks (Windows only; False on Linux)."""
        return self._caption_fixed_on_top

    @property
    def title_strip_at_bottom(self) -> bool:
        """A card that opens downward is mirrored whole, its title strip at the bottom, except where the top is the
        window caption: there the strip stays on top, or the gear would sit in the caption."""
        return self.opens_downward and not self._caption_fixed_on_top

    @property
    def has_agents(self) -> bool:
        """Some agent's executable is found. Without one the card shows neither the launch line nor the tiles, only
        the way to Installations, where agents can be installed."""
        return self._has_agents

    @property
    def no_agents(self) -> bool:
        return not self._has_agents

    @property
    def default_folder(self) -> str:
        """Where "New agent" starts (pinned, last or home): the launch line under the title strip."""
        return self._default_folder

    @property
    def folder_pinned(self) -> bool:
        """The default folder is pinned: the launch line shows a pin before it."""
        return self._folder_pinned

    @property
    def launch_name(self) -> str:
        """What "New agent" starts: the selected tile's "Claude · Work", "Codex"; empty without a tile."""
        return self._launch_name

    @property
    def has_launch_name(self) -> bool:
        return len(self._launch_name) > 0

    @property
    def new_agent_tip(self) -> str:
        """ "New agent" button tooltip: what the selected tile starts ("Claude · Work", "Codex") and the folder."""
        return self._new_agent_tip

    @property
    def session_summary(self) -> str:
        """The title strip's "2 working · 1 idle"."""
        return self._session_summary

    @property
    def sessions(self) -> tuple[SessionItem, ...]:
        return self._sessions

    @property
    def has_no_sessions(self) -> bool:
        return not self._sessions

    @property
    def session_count(self) -> str:
        return self._session_count

    @property
    def recent(self) -> tuple[RecentItem, ...]:
        return self._recent

    @property
    def has_recent(self) -> bool:
        return len(self._recent) > 0

    @property
    def recent_folders(self) -> tuple[str, ...]:
        """Recent folders of every agent, newest first (the arrow's "new agent in…" menu); not watched."""
        return self._recent_folders

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None
