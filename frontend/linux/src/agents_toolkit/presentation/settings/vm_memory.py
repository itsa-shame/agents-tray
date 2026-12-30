"""The settings' Memory page (docs/shared-memory/PLAN.md; the Windows client's SettingsViewModel keeps a
MemoryViewModel the same way): `memory`, the page's own view model, read when the page shows and told each
memory.changed by the shell."""

from __future__ import annotations

from agents_toolkit.presentation.memory.memory_view_model import MemoryViewModel
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MemoryInfo


class MemoryPart(SettingsBase):
    _memory_model: MemoryViewModel

    def _init_memory(self) -> None:
        self._memory_model = MemoryViewModel(self._actions, self._t)

    @property
    def memory(self) -> MemoryViewModel:
        """Settings › Agents › Memory."""
        return self._memory_model

    def show_memory(self, info: MemoryInfo) -> None:
        """The store as memory.changed told it: a download's progress, a start, a stop, a failure."""
        self._memory_model.show(info)

    def _show_memory_texts(self, texts: Texts) -> None:
        self._memory_model.show_texts(texts)

    def _read_memory(self) -> None:
        self._memory_model.refresh()
