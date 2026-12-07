"""The agents page, like an IDE's table settings (UI/Components/Settings/ViewModels/SettingsViewModel.Subscriptions.cs).

A select picks the agent type (the installed ones), the table lists its subscriptions. The toolbar adds ("+": a
subscription in the form under the table; for Codex and Antigravity the main one's sign-in first), removes and renames
the selected row; a double click renames too. The radio drafts the default; adding, renaming and removing happen at
once (they have their own confirmations). A search hit on another type's row switches the select.
"""

from __future__ import annotations

import logging

from agents_tray.domain import agents
from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings import settings_keys as keys
from agents_tray.presentation.settings.editors import AddFolderEditor, AddSubscriptionEditor, RenameEditor, SeedChoice
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.settings.rows import SubscriptionRow
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.vm_base import AGENT_ORDER, SettingsBase
from agents_tray.presentation.settings.vm_support import start
from agents_tray.protocol.models import AgentKind, DefaultChoice

_log = logging.getLogger(__name__)


class SubscriptionsPart(SettingsBase):
    _adding: bool
    _adding_folder: bool
    _agent_type: AgentKind | None
    _agent_type_options: tuple[SelectOption[AgentKind], ...]
    _renaming_id: str | None
    _rows: tuple[SubscriptionRow, ...]
    _selected_row_id: str | None
    _rename_editor: RenameEditor
    _add: AddSubscriptionEditor
    _add_folder: AddFolderEditor

    def _init_subscriptions(self) -> None:
        self._adding = False
        self._adding_folder = False
        self._agent_type = None
        self._agent_type_options = ()
        self._renaming_id = None
        self._rows = ()
        self._selected_row_id = None
        self._rename_editor = RenameEditor(self._save_rename, self._cancel_rename)
        self._add = AddSubscriptionEditor(self._confirm_add, self._cancel_add, self._actions.open_setup_token)
        self._add_folder = AddFolderEditor(self._confirm_add_folder, self._cancel_add_folder)

    @property
    def agent_type_options(self) -> tuple[SelectOption[AgentKind], ...]:
        """The agent types the select offers: installed, or with a subscription saved."""
        return self._agent_type_options

    @property
    def selected_agent_type(self) -> AgentKind:
        return self._shown_agent_type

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
    def can_add_row(self) -> bool:
        """ "+": another Claude subscription; for Codex and Antigravity the main one's sign-in, then more."""
        agent = self._shown_agent_type
        if agent == AgentKind.CLAUDE:
            return not self._adding
        return not self._is_signed_in(agent) or not self.show_folder_add_form

    @property
    def add_tip(self) -> str:
        agent = self._shown_agent_type
        if agent == AgentKind.CLAUDE:
            return self._t.add_claude_subscription
        if not self._is_signed_in(agent):
            return self._t.sign_in
        return (
            self._t.add_antigravity_subscription if agent == AgentKind.ANTIGRAVITY else self._t.add_codex_subscription
        )

    @property
    def can_remove_row(self) -> bool:
        tile = self._selected_tile
        return tile is not None and tile.can_remove

    @property
    def can_rename_row(self) -> bool:
        tile = self._selected_tile
        return tile is not None and agents.has_subscriptions(tile.agent)

    @property
    def show_add_form(self) -> bool:
        return self._adding and self._shown_agent_type == AgentKind.CLAUDE

    @property
    def show_folder_add_form(self) -> bool:
        """The form of a new Codex or Antigravity subscription, while the table shows that agent."""
        return self._adding_folder and self._shown_agent_type == self._add_folder.agent

    @property
    def add(self) -> AddSubscriptionEditor:
        """The new Claude subscription's form under the table."""
        return self._add

    @property
    def add_folder(self) -> AddFolderEditor:
        """The new Codex or Antigravity subscription's form under the table."""
        return self._add_folder

    @property
    def _shown_agent_type(self) -> AgentKind:
        """The type the table shows: the chosen one, else the saved default's, else the first."""
        types = self._agent_types()
        if self._agent_type is not None and self._agent_type in types:
            return self._agent_type
        saved = self._tile(self._saved_default_id or "")
        if saved is not None and saved.agent in types:
            return saved.agent
        return types[0] if types else AgentKind.CLAUDE

    @property
    def _selected_tile(self) -> AccountRow | None:
        if self._selected_row_id is None:
            return None
        tile = self._tile(self._selected_row_id)
        return tile if tile is not None and tile.agent == self._shown_agent_type else None

    def begin_add_folder(self, agent: AgentKind) -> None:
        """The card's "+" → Codex or Antigravity once its main subscription is signed in: the agents page with its form
        open."""
        self._select_page(SettingsPageId.SUBSCRIPTIONS)
        self._agent_type = agent
        self._selected_row_id = None
        self._start_add_folder(agent)

    def cancel_editing(self) -> bool:
        """Esc in the settings: stops a rename or an add in progress first. True when there was one."""
        editing = self._renaming_id is not None or self._adding or self._adding_folder
        self._cancel_rename()
        self._cancel_add()
        self._cancel_add_folder()
        return editing

    def choose_agent_type(self, agent: AgentKind) -> None:
        """The agent type select."""
        self._agent_type = agent
        self._selected_row_id = None
        self._cancel_rename()
        self._cancel_add()
        self._cancel_add_folder()
        self._update_subscriptions()

    def select_row(self, account_id: str) -> None:
        """A tap on a row: the toolbar acts on it."""
        self._selected_row_id = account_id
        self._update_subscriptions()

    def choose_default(self, account_id: str) -> None:
        """The radio (C#: Choose): the row is selected and its subscription or login becomes the drafted default."""
        tile = self._tile(account_id)
        if tile is not None:
            self._selected_row_id = account_id
            self._change(self._with_draft(default=DefaultChoice(id=tile.id, agent=tile.agent)))

    def add_row(self) -> None:
        """The toolbar's "+"."""
        agent = self._shown_agent_type
        if agent == AgentKind.CLAUDE:
            self._start_add()
        elif not self._is_signed_in(agent):
            self._actions.sign_in(agent)
        elif agents.has_folders(agent):
            self._start_add_folder(agent)

    def remove_row(self) -> None:
        """The toolbar's "−": the backend asks before removing."""
        tile = self._selected_tile
        if tile is not None and tile.can_remove:
            start(self._actions.remove_account(tile), _log, "removing a subscription")

    def rename_row(self) -> None:
        """The toolbar's ✎."""
        tile = self._selected_tile
        if tile is not None:
            self.start_rename(tile.id)

    def start_rename(self, account_id: str) -> None:
        """A double click on a row: its name becomes a text box (the row's editor)."""
        tile = self._tile(account_id)
        if tile is None or not agents.has_subscriptions(tile.agent):
            return
        self._cancel_add()
        self._cancel_add_folder()
        self._selected_row_id = account_id
        self._renaming_id = account_id
        self._rename_editor.name = tile.name
        self._rename_editor.error = None
        self._update_subscriptions()

    def _agent_types(self) -> tuple[AgentKind, ...]:
        return tuple(
            agent
            for agent in AGENT_ORDER
            if agent in self._installed or any(tile.agent == agent for tile in self._tiles)
        )

    def _is_signed_in(self, agent: AgentKind) -> bool:
        """The agent's own login: Claude always; the main Codex or Antigravity subscription (not the others, which have
        folders of their own)."""
        return (
            agent == AgentKind.CLAUDE
            or agent in self._signed_in
            or any(tile.agent == agent and tile.id == agents.login_id(agent) for tile in self._tiles)
        )

    def _save_rename(self) -> None:
        start(self._save_rename_async(), _log, "renaming a subscription")

    async def _save_rename_async(self) -> None:
        renaming = self._renaming_id
        if renaming is None:
            return
        error = await self._actions.rename_account(renaming, self._rename_editor.name)
        # The rename was left (Esc, another subscription) while the backend saved it.
        if self._renaming_id != renaming:
            return
        self._rename_editor.error = error
        if error is None:
            self._cancel_rename()

    def _cancel_rename(self) -> None:
        if self._renaming_id is None:
            return
        self._renaming_id = None
        self._rename_editor.error = None
        self._update_subscriptions()

    def _start_add(self) -> None:
        self._cancel_rename()
        self._cancel_add_folder()
        self._add.reset()
        self._adding = True
        self._update_subscriptions()

    async def _confirm_add(self) -> None:
        self._add.busy = True
        try:
            self._add.error = await self._actions.add_account(self._add.name, self._add.token)
            if self._add.error is None:
                self._cancel_add()
        finally:
            self._add.busy = False

    def _cancel_add(self) -> None:
        if not self._adding:
            return
        self._adding = False
        self._add.reset()
        self._update_subscriptions()

    def _start_add_folder(self, agent: AgentKind) -> None:
        """Opens the agent's form, offering what its main folder has to copy."""
        start(self._start_add_folder_async(agent), _log, "opening a new subscription's form")

    async def _start_add_folder_async(self, agent: AgentKind) -> None:
        seeds = await self._actions.seed_choices(agent)
        self._cancel_rename()
        self._cancel_add()
        self._add_folder.reset(agent, self._t, tuple(SeedChoice(item, self._t.seed_name(item)) for item in seeds))
        self._adding_folder = True
        self._update_subscriptions()

    async def _confirm_add_folder(self) -> None:
        self._add_folder.busy = True
        try:
            form = self._add_folder
            form.error = await self._actions.add_folder_account(form.agent, form.name, form.chosen)
            if form.error is None:
                self._cancel_add_folder()
        finally:
            self._add_folder.busy = False

    def _cancel_add_folder(self) -> None:
        if not self._adding_folder:
            return
        self._adding_folder = False
        self._add_folder.reset(self._add_folder.agent, self._t, ())
        self._update_subscriptions()

    def _update_subscriptions(self) -> None:
        if self._renaming_id is not None and self._tile(self._renaming_id) is None:
            # Removed meanwhile.
            self._renaming_id = None
        self._set(
            "agent_type_options",
            tuple(SelectOption(agent, agents.display_name(agent)) for agent in self._agent_types()),
        )
        self._follow_search()
        agent = self._shown_agent_type
        if self._selected_row_id is not None:
            selected = self._tile(self._selected_row_id)
            if selected is None or selected.agent != agent:
                self._selected_row_id = None
        self._set("rows", tuple(self._row(tile) for tile in self._tiles if tile.agent == agent))
        self.changed(
            "selected_agent_type",
            "has_rows",
            "has_no_rows",
            "empty_text",
            "can_add_row",
            "add_tip",
            "can_remove_row",
            "can_rename_row",
            "show_add_form",
            "show_folder_add_form",
        )

    def _follow_search(self) -> None:
        """A search that finds rows only under another agent type shows that type."""
        found: list[AgentKind] = []
        for tile in self._tiles:
            if keys.agent(tile.id) in self._match.keys and tile.agent not in found:
                found.append(tile.agent)
        if found and self._shown_agent_type not in found:
            self._agent_type = found[0]

    def _row(self, tile: AccountRow) -> SubscriptionRow:
        """A subscription shows its own name and the plan, or "signed in"."""
        editing = tile.id == self._renaming_id
        return SubscriptionRow(
            id=tile.id,
            name=tile.name,
            plan=tile.plan_name if tile.plan_name else self._t.signed_in,
            is_default=tile.id == self._shown_default_id,
            is_selected=tile.id == self._selected_row_id,
            is_match=keys.agent(tile.id) in self._match.keys,
            is_editing=editing,
            editor=self._rename_editor if editing else None,
            t=self._t,
        )
