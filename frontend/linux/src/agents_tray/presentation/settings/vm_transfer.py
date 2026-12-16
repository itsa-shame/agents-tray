"""The Subscriptions page's copy to another agent and a subscription's shared memory switch
(docs/shared-memory/PLAN.md; the Windows client's Components/Settings/ViewModels/SettingsViewModel.Transfer.cs and
SettingsViewModel.SharedMemory.cs).

The toolbar opens the copy form for the selected subscription, with the machine's subscriptions of other agents as
targets; a new subscription's form lists the machine's subscriptions as sources. The switch under the table says
whether the selected subscription of this computer is connected to the common memory; it saves at once.
"""

from __future__ import annotations

import logging

from agents_tray.domain import agents
from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.transfer_editor import TransferEditor
from agents_tray.presentation.settings.vm_base import SettingsBase
from agents_tray.presentation.settings.vm_support import start
from agents_tray.protocol.models import AgentKind, TransferKind

_log = logging.getLogger(__name__)

_ALL_KINDS: tuple[TransferKind, ...] = tuple(TransferKind)
_NEW_FOLDER_KINDS: tuple[TransferKind, ...] = (TransferKind.SKILLS, TransferKind.RULES, TransferKind.SERVERS)


class TransferPart(SettingsBase):
    _transfer_key: str | None
    _transfer_target: str | None
    _transfer: TransferEditor

    def _init_transfer(self) -> None:
        self._transfer_key = None
        self._transfer_target = None
        self._transfer = TransferEditor(self._t, self._confirm_transfer, self._cancel_transfer, self._choose_target)

    # Connect to common memory.

    @property
    def show_memory_connection(self) -> bool:
        """The selected subscription is this computer's: it has the switch."""
        tile = self._selected_tile
        return tile is not None and tile.machine_id is None

    @property
    def is_memory_connected(self) -> bool:
        tile = self._selected_tile
        return tile is not None and tile.shared_memory

    @property
    def memory_connection_help(self) -> str:
        """What the switch does; that nothing is written while shared memory is off on this computer; for Codex, that
        the new hooks wait for a review there."""
        t = self._t
        if self._config is None or not self._config.shared_memory:
            return f"{t.memory_connect_help} {t.memory_connect_off}"
        tile = self._selected_tile
        if self.is_memory_connected and tile is not None and tile.agent == AgentKind.CODEX:
            return f"{t.memory_connect_help} {t.memory_connect_codex}"
        return t.memory_connect_help

    def toggle_memory_connection(self) -> None:
        tile = self._selected_tile
        if tile is not None and tile.machine_id is None:
            start(self._toggle_memory_async(tile), _log, "changing a subscription's shared memory switch")

    async def _toggle_memory_async(self, tile: AccountRow) -> None:
        self._set_subscriptions_error(
            await self._actions.set_shared_memory(tile.machine_id, tile.id, not tile.shared_memory)
        )

    # Copy to another agent.

    @property
    def can_transfer(self) -> bool:
        """A subscription is selected and its machine has one of another agent to copy into."""
        tile = self._selected_tile
        return self._transfer_key is None and tile is not None and len(self._transfer_targets(tile)) > 0

    @property
    def show_transfer_form(self) -> bool:
        return self._transfer_key is not None

    @property
    def transfer(self) -> TransferEditor:
        return self._transfer

    def start_transfer(self) -> None:
        tile = self._selected_tile
        targets = self._transfer_targets(tile) if tile is not None else ()
        if tile is None or not targets:
            return
        self._stop_subscription_edits()
        self._set_subscriptions_error(None)
        self._transfer_key = tile.key
        self._transfer_target = None
        t = self._t
        self._transfer.open(
            t,
            t.format_with(t.transfer_title, tile.name),
            tuple(SelectOption(target.key, self._source_text(target)) for target in targets),
        )
        self._update_subscriptions()
        if len(targets) == 1:
            self._choose_target(targets[0].key)

    def _choose_target(self, key: str) -> None:
        source = self._tile(self._transfer_key) if self._transfer_key is not None else None
        target = self._tile(key)
        if source is None or target is None:
            return
        self._transfer_target = key
        t = self._t
        # Both by name and agent: the main subscriptions of two agents are both "Main".
        help_text = t.format_with(
            t.transfer_help, self._source_text(source), self._source_text(target), agents.display_name(target.agent)
        )
        self._transfer.aim(key, help_text, lambda kind: t.transfer_kind_name(kind, source.agent, target.agent))
        start(self._preview_transfer_async(source.key, key), _log, "comparing with another agent's subscription")

    async def _preview_transfer_async(self, source_key: str, target_key: str) -> None:
        source = self._tile(source_key)
        target = self._tile(target_key)
        if source is None or target is None:
            return
        self._transfer.busy = True
        try:
            answer = await self._actions.transfer_preview(
                target.machine_id, target.id, target.agent, (source.id,), _ALL_KINDS
            )
            # The form was closed or another target chosen meanwhile.
            if self._transfer_key != source_key or self._transfer_target != target_key:
                return
            if answer.report is not None:
                t = self._t
                machine = target.machine_id
                agent = target.agent
                self._transfer.show(
                    answer.report,
                    lambda change: t.transfer_lines(change, agent, lambda id: self._source_name(machine, id), False),
                )
            else:
                self._transfer.fail(answer.error or self._t.action_error)
        finally:
            self._transfer.busy = False

    async def _confirm_transfer(self) -> None:
        source_key = self._transfer_key
        target_key = self._transfer_target
        source = self._tile(source_key) if source_key is not None else None
        target = self._tile(target_key) if target_key is not None else None
        if source is None or target is None or not self._transfer.can_apply:
            return
        self._transfer.busy = True
        try:
            answer = await self._actions.transfer(target.machine_id, target.id, (source.id,), self._transfer.chosen)
            if self._transfer_key != source_key or self._transfer_target != target_key:
                return
            if answer.report is not None:
                self._transfer.finish(answer.report)
            else:
                self._transfer.fail(answer.error or self._t.action_error)
        finally:
            self._transfer.busy = False

    def _cancel_transfer(self) -> None:
        if self._transfer_key is None:
            return
        self._transfer_key = None
        self._transfer_target = None
        self._update_subscriptions()

    # A new subscription's sources.

    async def _preview_add_sources(self, agent: AgentKind, sources: tuple[str, ...]) -> tuple[str, ...] | None:
        """What the ticked sources would copy into a new folder of the agent on the machine shown, in lines; None when
        the backend refused."""
        machine = self._shown_subscriptions_machine
        answer = await self._actions.transfer_preview(machine, None, agent, sources, _NEW_FOLDER_KINDS)
        if answer.report is None:
            return None
        t = self._t
        several = len(sources) > 1
        return tuple(
            line
            for change in answer.report.changes
            for line in t.transfer_lines(change, agent, lambda id: self._source_name(machine, id), several)
        )

    def _add_sources(self, machine: str | None) -> tuple[tuple[str, str], ...]:
        """The machine's subscriptions a new one can take from, as the form lists them: (id, text)."""
        return tuple((tile.id, self._source_text(tile)) for tile in self._tiles if tile.machine_id == machine)

    def _transfer_targets(self, source: AccountRow) -> tuple[AccountRow, ...]:
        """The machine's subscriptions of other agents."""
        return tuple(
            tile for tile in self._tiles if tile.machine_id == source.machine_id and tile.agent != source.agent
        )

    def _source_text(self, tile: AccountRow) -> str:
        """ "Work (Codex)"."""
        return self._t.format_with(self._t.add_source_name, tile.name, agents.display_name(tile.agent))

    def _source_name(self, machine: str | None, id: str) -> str:
        """A source subscription's name by its id on the machine; the id when it is not listed."""
        tile = next((tile for tile in self._tiles if tile.machine_id == machine and tile.id == id), None)
        return self._source_text(tile) if tile is not None else id

    def _raise_transfer(self) -> None:
        self.changed("can_transfer", "show_transfer_form")
        self.changed("show_memory_connection", "is_memory_connected", "memory_connection_help")

    def _show_transfer_texts(self) -> None:
        self._cancel_transfer()
