"""The settings' Shared toolkit page (docs/shared-toolkit/PLAN.md; the Windows client's SettingsViewModel keeps a
ToolkitViewModel the same way): `toolkit`, the page's own view model, read when the page shows and told each
toolkit.changed by the shell; this part names the toolkit's folders for it and gives it the subscriptions."""

from __future__ import annotations

from agents_toolkit.domain import agents
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.toolkit.view_model import ToolkitViewModel
from agents_toolkit.protocol.models import ToolkitInfo

_LOCAL = "local"


class ToolkitPart(SettingsBase):
    _toolkit_model: ToolkitViewModel

    def _init_toolkit(self) -> None:
        self._toolkit_model = ToolkitViewModel(self._actions, self._t)
        self._toolkit_model.open_sheet = self._open_sheet
        self._toolkit_model.folder_name = self._toolkit_folder_name
        self._toolkit_model.conflicts_changed = self._update_nav

    @property
    def toolkit(self) -> ToolkitViewModel:
        """Settings › Agents › Shared toolkit."""
        return self._toolkit_model

    def show_toolkit(self, info: ToolkitInfo) -> None:
        """The toolkit as toolkit.changed told it: a pass, its start, the setting."""
        self._toolkit_model.show(info)

    def _show_toolkit_texts(self, texts: Texts) -> None:
        self._toolkit_model.show_texts(texts)

    def _read_toolkit(self) -> None:
        self._toolkit_model.refresh()

    def _show_toolkit_rows(self) -> None:
        """Every machine's subscriptions on the page, named with their machines."""
        self._toolkit_model.show_subscriptions(self._tiles)

    @property
    def _toolkit_marked(self) -> bool:
        """The toolkit's conflicts wait: a dot after its page in the tree."""
        return self._toolkit_model.has_conflicts

    def _toolkit_folder_name(self, folder_id: str) -> str:
        """ "Work (Claude)", on a server "Work (Codex) · build-box"; the id itself when it is not known."""
        machine, _, account_id = folder_id.partition("/")
        machine_id = None if machine == _LOCAL else machine
        tile = next((tile for tile in self._tiles if tile.id == account_id and tile.machine_id == machine_id), None)
        if tile is None:
            return folder_id
        t = self._t
        agent = agents.display_name(tile.agent)
        if machine_id is None:
            return t.format_with(t.toolkit_folder_name, tile.name, agent)
        server = next((known.name for known in self._all_machines if known.id == machine_id), machine_id)
        return t.format_with(t.toolkit_folder_on_server, tile.name, agent, server)
