"""The sheet over the settings window (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/SettingsViewModel.Sheets.cs): one at a time; a page, or a page's own view model
(Memory, Machines), opens it, and it goes when it closes itself or the settings close.

What the view watches: `sheet` (a SheetViewModel or None) and `has_sheet`."""

from __future__ import annotations

from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel


class SheetsPart(SettingsBase):
    _sheet: SheetViewModel | None

    def _init_sheets(self) -> None:
        self._sheet = None

    @property
    def sheet(self) -> SheetViewModel | None:
        """The open sheet; None while none is."""
        return self._sheet

    @property
    def has_sheet(self) -> bool:
        return self._sheet is not None

    def _open_sheet(self, sheet: SheetViewModel) -> None:
        """Opens a sheet over the window; one already open closes first, as Cancel would close it."""
        if self._sheet is not None:
            self._sheet.close()
        sheet.closed.connect(lambda: self._sheet_closed(sheet))
        self._sheet = sheet
        self.changed("sheet", "has_sheet")

    def _close_sheet(self) -> None:
        """The settings closed (or a page moves on) under an open sheet: it goes as Cancel would close it."""
        if self._sheet is not None:
            self._sheet.close()

    def _sheet_closed(self, sheet: SheetViewModel) -> None:
        if self._sheet is sheet:
            self._sheet = None
            self.changed("sheet", "has_sheet")
