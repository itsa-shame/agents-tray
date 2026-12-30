"""A server's update in a sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Machines/ViewModels/UpdateSheetViewModel.cs): why it needs one, Update, then the run's steps and what it
did. The run is the Machines page's own (MachinesViewModel.update_run), so closing the sheet leaves it running and
opening it again shows it; a failed update can run again."""

from __future__ import annotations

from typing import TYPE_CHECKING

from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts

if TYPE_CHECKING:
    from agents_toolkit.presentation.machines.machines_view_model import MachinesViewModel


class UpdateSheet(SheetViewModel):
    def __init__(self, machines: MachinesViewModel, texts: Texts) -> None:
        super().__init__(texts)
        self._machines = machines
        self._machine_name = machines.selected.name
        self._unwatch = machines.watch_all(lambda _: self.raise_frame())

    @property
    def machines(self) -> MachinesViewModel:
        return self._machines

    @property
    def id(self) -> str:
        return "update"

    @property
    def title(self) -> str:
        return self.t.format_with(self.t.update_sheet_title, self._machine_name)

    @property
    def primary_text(self) -> str | None:
        """Update until it runs; again after a failure, not after a success."""
        machines = self._machines
        return None if machines.update_run.is_running or machines.has_update_done else self.t.update_machine

    @property
    def primary_id(self) -> str:
        return "machine-update-run"

    @property
    def can_primary(self) -> bool:
        return self._machines.can_update

    @property
    def close_text(self) -> str:
        return self.t.close if self._machines.shows_update else self.t.cancel

    def _primary(self) -> None:
        self._machines.update()

    def _on_closing(self) -> None:
        self._unwatch()
