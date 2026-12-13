"""The card's content (UI/Components/Card/ViewModels/CardViewModel.cs).

A tile per subscription and agent login (limit rings around the agent's mark, the selected tile's details below; "New
agent" and the arrow's folder menu start the selected tile's agent), active and recent sessions, and panels in place of
the whole card (the session search and the settings where they do not open in windows of their own). "+" asks which
agent the subscription is for; the shell opens the Add subscription window for it.

The C# class is split: view_model_state.py (fields, events, the title strip's and the sessions' properties),
view_model_tiles.py (tiles, pages, views, tile menus), view_model_panels.py (the search, the settings) and
this module (construction, `apply`, the launch line). C# made its SettingsViewModel; here it is handed in as `settings`
(card.settings_port.CardSettings). C#'s commands are methods:

    NewAgentCommand -> new_agent()              FoldersMenuCommand -> show_folders_menu()
    AddMenuCommand -> show_add_menu()           ViewMenuCommand -> show_view_menu()
    OpenSearchCommand -> open_search()          OpenSettingsCommand (the gear) -> request_settings()
    OpenInstallationsCommand -> request_installations()
    PreviousPageCommand / NextPageCommand -> previous_page() / next_page()   PageDot.Go -> go_to_page(index)

Rows bind to `RowCommands` (card.items): an item's `commands.<name>(parameter)`.

The property names a view must watch (each is raised through `changed(name)`):

    title strip, launch line: t, direction, opens_downward, title_strip_at_bottom, session_summary, has_agents,
        no_agents, default_folder, folder_pinned, launch_name, has_launch_name, new_agent_tip
    launching (view_model_launching.py): is_launching, new_agent_button_tip
    tiles: accounts, tile_rows, list_tiles, tile_mode, show_tile_rows, show_tile_list, view_icon, hidden_tile_count,
        all_tiles_hidden, page_dots, show_pager, can_go_to_previous_page, can_go_to_next_page, tile_query
    sessions: sessions, has_no_sessions, session_count, recent, has_recent, error, has_error
    panels: searching, show_search_panel, settings_open, show_settings_panel, show_main

Never raised (read when needed): search_in_card, settings_in_card, caption_fixed_on_top, show_hotkeys, search,
settings, selected_tile, recent_folders.
"""

from __future__ import annotations

import dataclasses
import logging
from collections.abc import Sequence
from datetime import datetime

from agents_tray.domain import config, history, sessions, tile_looks
from agents_tray.domain.text import distinct_ignore_case, fold
from agents_tray.presentation.card import card_rows, recent_list
from agents_tray.presentation.card.items import RowCommands, SessionItem
from agents_tray.presentation.card.models import AccountRow, RecentRow, SessionRow
from agents_tray.presentation.card.recent_places import RecentPlaces
from agents_tray.presentation.card.settings_port import CardSettings, PublishedState
from agents_tray.presentation.card.view_model_launching import LaunchingMixin
from agents_tray.presentation.card.view_model_machines import MachinesMixin, attach_key
from agents_tray.presentation.card.view_model_panels import PanelsMixin
from agents_tray.presentation.card.view_model_state import RECENT_FOLDER_COUNT, RECENT_SESSION_COUNT
from agents_tray.presentation.card.view_model_tiles import account_rows
from agents_tray.presentation.history.items import RecentItem
from agents_tray.presentation.history.view_model import SessionSearchViewModel
from agents_tray.presentation.shell.actions import CardActions
from agents_tray.presentation.tasks import spawn
from agents_tray.presentation.texts import Texts, state_texts
from agents_tray.protocol.models import AccountsState, RecentSession, SessionsSnapshot, is_local_machine

__all__ = ["RECENT_FOLDER_COUNT", "RECENT_SESSION_COUNT", "CardViewModel"]

_log = logging.getLogger(__name__)


class CardViewModel(MachinesMixin, PanelsMixin, LaunchingMixin):
    def __init__(
        self,
        actions: CardActions,
        texts: Texts,
        search_in_card: bool,
        settings_in_card: bool,
        settings: CardSettings,
        show_hotkeys: bool,
        *,
        caption_fixed_on_top: bool = False,
    ) -> None:
        """search_in_card / settings_in_card: the search / the settings open inside the card (where the platform has
        no window for them). show_hotkeys: the settings offer global shortcuts. caption_fixed_on_top: C#'s init-only
        CaptionFixedOnTop (Windows)."""
        super().__init__(actions, texts, search_in_card, settings_in_card, settings, show_hotkeys, caption_fixed_on_top)
        self._rows = RowCommands(
            remove_account=self._remove_account,
            focus=self._focus,
            open_folder=actions.open_folder,
            stop=self._stop,
            resume=self._resume,
            select_account=self._select_account,
            tile_menu=self.tile_menu_requested.emit,
            config_menu=self.config_menu_requested.emit,
            toggle_pin=actions.toggle_pinned_session,
            resolve=self._request_folder,
        )
        self._search = SessionSearchViewModel(self._rows, texts, self.close_search)
        self._search.folders_read.connect(lambda: self._settings.set_known_folders(self._known_folders()))

    def apply(self, snapshot: SessionsSnapshot, state: PublishedState) -> None:
        """A scan's sessions and limits with the settings and subscriptions as the backend published them."""
        texts = state_texts(state)
        subscriptions = state.accounts
        if self._set("has_agents", sessions.any_agent(snapshot)):
            self.changed("no_agents")
        show_agent = len(snapshot.installed) > 1
        if self._set("t", texts):
            self.changed("new_agent_button_tip")
        self._set("default_folder", config.default_folder(state.config))
        self._set("folder_pinned", state.config.pinned_folder is not None)
        self._view = state.config.subscription_view
        self._looks = state.config.tiles
        rows = account_rows(snapshot, state, texts, show_agent, self._launch_apps, self._machines)
        shown = [row for row in rows if not tile_looks.is_hidden(self._looks, row.key)]
        self._show_accounts(shown)
        self._set_hidden_tile_count(len(rows) - len(shown))
        self.changed("all_tiles_hidden")
        self._attaching = self._fresh_attaches(snapshot)
        self._show_sessions(snapshot, texts, subscriptions, show_agent)
        if snapshot.detailed:
            self._recent_sessions = snapshot.recent
            self._recent_folders = snapshot.recent_folders
            self._settings.set_launch_folders(self._recent_folders, _folder_uses(snapshot.recent))
        self._show_recent(snapshot, state, texts, show_agent)
        self._search.apply_config(state.config.history, state.config.pinned_sessions, subscriptions)
        self._settings.set_known_folders(self._known_folders())

        # The settings list every subscription, hidden tiles too (that is where they come back); each page takes the
        # machines it shows.
        self._settings.apply(state, rows, snapshot)

    def new_agent(self) -> None:
        """ "New agent": starts the selected tile's agent in the default folder, while its machine can be reached."""
        tile = self.selected_tile
        if tile is not None and tile.is_available:
            self._actions.new_agent_on(tile, None)

    def show_folders_menu(self) -> None:
        """The arrow next to "New agent" (folders_menu_requested)."""
        self.folders_menu_requested.emit()

    def _show_sessions(
        self, snapshot: SessionsSnapshot, texts: Texts, subscriptions: AccountsState, show_agent: bool
    ) -> None:
        """Active sessions, their count and the title strip's summary; the scan's error."""
        mappings = self._folder_mappings
        items = tuple(
            SessionItem(
                dataclasses.replace(
                    card_rows.session(
                        active,
                        texts,
                        subscriptions,
                        show_agent,
                        snapshot.now,
                        mappings,
                        self._machine_name_of(active.machine_id),
                    ),
                    attaching=sessions.is_detached(active)
                    and attach_key(active.machine_id, active.pid) in self._attaching,
                ),
                self._rows,
                texts,
            )
            for active in snapshot.sessions
        )
        if self._set("sessions", items):
            self.changed("has_no_sessions")
        self._set("session_count", str(len(items)) if items else "")
        working = sum(1 for active in snapshot.sessions if sessions.working(active))
        self._set("session_summary", texts.session_summary(working, len(snapshot.sessions) - working))
        if self._set("error", None if snapshot.error is None else texts.read_error):
            self.changed("has_error")

    def _show_recent(self, snapshot: SessionsSnapshot, state: PublishedState, texts: Texts, show_agent: bool) -> None:
        """Pinned sessions first, in the places of the newest others (a running one shows under Active sessions)."""
        running = {active.session_id for active in snapshot.sessions}
        places = RecentPlaces(self._folder_mappings, self._machines)
        entries = recent_list.compose(
            self._recent_sessions, state.config.pinned_sessions, running, RECENT_SESSION_COUNT
        )
        recent = tuple(
            RecentItem(
                card_rows.recent(
                    entry.session, texts, snapshot.now, show_agent, entry.is_pinned, state.accounts, places
                ),
                self._rows,
                texts,
            )
            for entry in entries
        )
        if self._set("recent", recent):
            self.changed("has_recent")

    def _known_folders(self) -> list[str]:
        """The project folders the settings' history page offers: the recent ones and every folder the history read."""
        return distinct_ignore_case([history.key(folder) for folder in (*self._recent_folders, *self._search.folders)])

    def _remove_account(self, row: AccountRow) -> None:
        spawn(self._actions.remove_account(row), _log, "removing a subscription")

    def _stop(self, row: SessionRow) -> None:
        spawn(self._actions.stop(row), _log, "stopping a session")

    def _resume(self, row: RecentRow) -> None:
        self.close_search()
        self._actions.resume(row)


def _folder_uses(recent: Sequence[RecentSession]) -> dict[str, datetime]:
    """When an agent last started in each folder of this computer, as the recent sessions tell, by folder key."""
    uses: dict[str, datetime] = {}
    for session in recent:
        if not is_local_machine(session.machine_id):
            continue
        key = fold(history.key(session.cwd))
        known = uses.get(key)
        if known is None or session.last_activity > known:
            uses[key] = session.last_activity
    return uses
