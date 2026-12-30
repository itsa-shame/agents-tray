"""A subscription's switch of the common memory (docs/shared-memory/PLAN.md; the Windows client's
Components/Settings/ViewModels/SettingsViewModel.SharedMemory.cs): the subscription's sheet has it, saved by Save."""

from __future__ import annotations

from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.protocol.models import AgentKind


class SharedMemoryPart(SettingsBase):
    def _memory_connection_help(self, tile: AccountRow, connected: bool) -> str:
        """What the switch does, with the switch as ticked in the subscription's sheet; that nothing is written while
        shared memory is off on this computer; for Codex, that the new hooks wait for a review there."""
        t = self._t
        if self._config is None or not self._config.shared_memory:
            return f"{t.memory_connect_help} {t.memory_connect_off}"
        if connected and tile.agent == AgentKind.CODEX:
            return f"{t.memory_connect_help} {t.memory_connect_codex}"
        return t.memory_connect_help
