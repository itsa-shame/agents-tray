"""The agents page, like an IDE's table settings (UI/Components/Settings/ViewModels/SettingsViewModel.Subscriptions.cs;
the machine select from the Windows client's R7).

A select picks the machine (shown once a server is stored: this computer or a server, decision 4: a server has its own
subscriptions), a select picks the agent type (the ones installed there), the table lists its subscriptions there. The
toolbar adds ("+": the Add subscription window for the agent and the machine shown), removes the selected row and
opens its sheet (✎, or a double click: the name, the browser profile, the shared memory; docs/settings-sheets/PLAN.md);
the master's buttons are in vm_master.py. The radio drafts the default (a subscription key: a
server's is `machine/id`); adding, renaming and removing happen at once on the machine shown (they have their own
confirmations). A search hit on another type's or machine's row switches the selects. A server that is not connected
shows its last subscriptions with a note; a change there is refused by the backend and told.
"""

from __future__ import annotations

import logging

from agents_tray.domain import agents
from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings import settings_keys as keys
from agents_tray.presentation.settings.rows import SubscriptionRow
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.sheets.subscription_sheet import SubscriptionSheet
from agents_tray.presentation.settings.vm_base import AGENT_ORDER, SettingsBase
from agents_tray.presentation.settings.vm_support import start
from agents_tray.protocol.models import (
    LOCAL_MACHINE_ID,
    AgentKind,
    DefaultChoice,
    SubscriptionBrowser,
    is_local_machine,
)

_log = logging.getLogger(__name__)


class SubscriptionsPart(SettingsBase):
    _agent_type: AgentKind | None
    _agent_type_options: tuple[SelectOption[AgentKind], ...]
    _rows: tuple[SubscriptionRow, ...]
    _selected_row_key: str | None
    _subs_machine: str | None

    def _init_subscriptions(self) -> None:
        self._agent_type = None
        self._agent_type_options = ()
        self._rows = ()
        self._selected_row_key = None
        self._subs_machine = None

    @property
    def agent_type_options(self) -> tuple[SelectOption[AgentKind], ...]:
        """The agent types the select offers: installed, or with a subscription saved."""
        return self._agent_type_options

    @property
    def selected_agent_type(self) -> AgentKind:
        return self._shown_agent_type

    @property
    def selected_subscriptions_machine(self) -> str:
        """The machine the agents page shows: "local", or a server's id."""
        shown = self._shown_subscriptions_machine
        return shown if shown is not None else LOCAL_MACHINE_ID

    @property
    def subscriptions_machine_note(self) -> str:
        """The machine shown is a server that is not connected: why, and that changes wait for it."""
        return self._machine_note(self._shown_subscriptions_machine)

    @property
    def has_subscriptions_machine_note(self) -> bool:
        return bool(self.subscriptions_machine_note)

    @property
    def rows(self) -> tuple[SubscriptionRow, ...]:
        return self._rows

    @property
    def has_rows(self) -> bool:
        return len(self._rows) > 0

    @property
    def has_no_rows(self) -> bool:
        return not self.has_rows

    @property
    def empty_text(self) -> str:
        """The empty table's text: nothing saved, or the agent is not signed in yet."""
        return self._t.nothing_to_show if self._is_signed_in(self._shown_agent_type) else self._t.not_signed_in

    @property
    def add_tip(self) -> str:
        agent = self._shown_agent_type
        if agent == AgentKind.CLAUDE:
            return self._t.add_claude_subscription
        return (
            self._t.add_antigravity_subscription if agent == AgentKind.ANTIGRAVITY else self._t.add_codex_subscription
        )

    @property
    def can_remove_row(self) -> bool:
        tile = self._selected_tile
        return tile is not None and tile.can_remove

    @property
    def can_edit_row(self) -> bool:
        """A row is selected: its sheet can open."""
        return self._selected_tile is not None

    @property
    def _shown_agent_type(self) -> AgentKind:
        """The type the table shows: the chosen one, else the saved default's, else the first."""
        types = self._agent_types()
        if self._agent_type is not None and self._agent_type in types:
            return self._agent_type
        saved = self._tile(self._saved_default_id or "")
        if saved is not None and saved.machine_id == self._shown_subscriptions_machine and saved.agent in types:
            return saved.agent
        return types[0] if types else AgentKind.CLAUDE

    @property
    def _shown_subscriptions_machine(self) -> str | None:
        """The server the page shows while it is stored; None for this computer."""
        chosen = self._subs_machine
        return chosen if chosen is not None and any(server.id == chosen for server in self._servers) else None

    @property
    def _selected_tile(self) -> AccountRow | None:
        if self._selected_row_key is None:
            return None
        tile = self._tile(self._selected_row_key)
        if tile is None or tile.agent != self._shown_agent_type:
            return None
        return tile if tile.machine_id == self._shown_subscriptions_machine else None

    def cancel_editing(self) -> bool:
        """Esc in the settings: closes a sheet or stops a rename on the Machines page first. True when there was one."""
        editing = self.has_sheet
        self._close_sheet()
        self._stop_subscription_edits()
        return self._machines_cancel_editing() or editing

    def choose_agent_type(self, agent: AgentKind) -> None:
        """The agent type select."""
        self._agent_type = agent
        self._selected_row_key = None
        self._stop_subscription_edits()
        self._update_subscriptions()

    def choose_subscriptions_machine(self, machine_id: str) -> None:
        """The machine select: "local" (this computer) or a server's id."""
        self._subs_machine = None if is_local_machine(machine_id) else machine_id
        self._agent_type = None
        self._selected_row_key = None
        self._stop_subscription_edits()
        self._update_subscriptions()

    def select_row(self, key: str) -> None:
        """A tap on a row (its subscription key): the toolbar acts on it."""
        self._selected_row_key = key
        self._update_subscriptions()

    def choose_default(self, key: str) -> None:
        """The radio (C#: Choose): the row is selected and its subscription or login becomes the drafted default."""
        tile = self._tile(key)
        if tile is not None:
            self._selected_row_key = key
            self._change(self._with_draft(default=DefaultChoice(id=tile.key, agent=tile.agent)))

    def add_row(self) -> None:
        """The toolbar's "+": the Add subscription window, which signs the agent in first where it is not."""
        self._actions.open_add_subscription(self._shown_subscriptions_machine, self._shown_agent_type)

    def remove_row(self) -> None:
        """The toolbar's "−": the backend asks before removing."""
        tile = self._selected_tile
        if tile is not None and tile.can_remove:
            start(self._actions.remove_account(tile), _log, "removing a subscription")

    def edit_row(self) -> None:
        """The toolbar's ✎: the selected subscription's sheet."""
        tile = self._selected_tile
        if tile is not None:
            self.open_subscription(tile.key)

    def open_subscription(self, key: str) -> None:
        """The subscription's sheet (a double click on its row too): the row is selected, so the browser profile's
        options are its own."""
        tile = self._tile(key)
        if tile is None:
            return
        self._close_sheet()
        self._stop_subscription_edits()
        self._selected_row_key = key
        self._update_subscriptions()
        drafted = self._draft.browsers

        async def save(name: str | None, memory: bool | None) -> str | None:
            return await self._save_subscription(tile, name, memory)

        self._open_sheet(
            SubscriptionSheet(
                tile,
                self._t,
                save,
                lambda: self._restore_browsers(drafted),
                lambda connected: self._memory_connection_help(tile, connected),
            )
        )

    async def _save_subscription(self, tile: AccountRow, name: str | None, memory: bool | None) -> str | None:
        """The sheet's Save: the new name, then the memory switch; the first refusal in words."""
        if name is not None:
            refused = await self._actions.rename_account(tile.machine_id, tile.id, name)
            if refused is not None:
                return refused
        if memory is None:
            return None
        return await self._actions.set_shared_memory(tile.machine_id, tile.id, memory)

    def _restore_browsers(self, drafted: tuple[SubscriptionBrowser, ...] | None) -> None:
        """Cancel in the sheet: the browser profiles as drafted before it opened."""
        if self._draft.browsers != drafted:
            self._change(self._with_draft(browsers=drafted))

    def _stop_subscription_edits(self) -> None:
        """Another agent type or machine shown, or another sheet coming: the open one closes as Cancel would."""
        self._close_sheet()
        self._cancel_sync()
        self._cancel_transfer()

    def _agent_types(self) -> tuple[AgentKind, ...]:
        """The agent types the select offers: installed on the machine shown, or with a subscription saved there."""
        machine = self._shown_subscriptions_machine
        installed = self._installed if machine is None else self._installed_on(machine)
        return tuple(
            agent
            for agent in AGENT_ORDER
            if agent in installed or any(tile.agent == agent and tile.machine_id == machine for tile in self._tiles)
        )

    def _is_signed_in(self, agent: AgentKind) -> bool:
        """The agent's own login on the machine shown: Claude always; the main Codex or Antigravity subscription (not
        the others, which have folders of their own). This computer: its scan, or the main subscription's tile. A
        server: its scan only, since a server's accounts carry every agent's main subscription, signed in or not."""
        machine = self._shown_subscriptions_machine
        if agent == AgentKind.CLAUDE:
            return True
        if machine is not None:
            return agent in self._signed_in_on(machine)
        return agent in self._signed_in or any(
            tile.agent == agent and tile.machine_id is None and tile.id == agents.login_id(agent)
            for tile in self._tiles
        )

    def _update_subscriptions(self) -> None:
        self._show_machine_options()
        self._follow_search()
        agent = self._shown_agent_type
        machine = self._shown_subscriptions_machine
        self._set(
            "agent_type_options",
            tuple(SelectOption(kind, agents.display_name(kind)) for kind in self._agent_types()),
        )
        if self._selected_row_key is not None:
            selected = self._tile(self._selected_row_key)
            if selected is None or selected.agent != agent or selected.machine_id != machine:
                self._selected_row_key = None
        self._set(
            "rows",
            tuple(self._row(tile) for tile in self._tiles if tile.agent == agent and tile.machine_id == machine),
        )
        self.changed(
            "selected_agent_type",
            "selected_subscriptions_machine",
            "subscriptions_machine_note",
            "has_subscriptions_machine_note",
            "has_rows",
            "has_no_rows",
            "empty_text",
            "add_tip",
            "can_remove_row",
            "can_edit_row",
        )
        self._raise_master()
        self._raise_transfer()
        self._update_browser()

    def _follow_search(self) -> None:
        """A search that finds rows only under another agent type or machine shows that one."""
        found = [tile for tile in self._tiles if keys.agent(tile.key) in self._match.keys]
        if not found or any(
            tile.agent == self._shown_agent_type and tile.machine_id == self._shown_subscriptions_machine
            for tile in found
        ):
            return
        self._subs_machine = found[0].machine_id
        self._agent_type = found[0].agent

    def _row(self, tile: AccountRow) -> SubscriptionRow:
        """A subscription shows its own name and the plan, or "signed in"; the row's id is its key."""
        return SubscriptionRow(
            id=tile.key,
            name=tile.name,
            plan=tile.plan_name if tile.plan_name else self._t.signed_in,
            is_default=tile.key == self._shown_default_id,
            is_selected=tile.key == self._selected_row_key,
            is_match=keys.agent(tile.key) in self._match.keys,
            t=self._t,
            is_master=tile.is_master,
        )
