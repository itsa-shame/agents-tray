"""The copy to another agent as a sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/Sheets/TransferSheetViewModel.cs): Target picks the subscription written to (the only
one is picked already), Choose ticks the kinds, Review lists what they change there with what its agent will not
honour, Copy writes them and Done says what it did. The work is TransferEditor's; closing the sheet ends the copy as
Cancel did on the page."""

from __future__ import annotations

from enum import IntEnum

from agents_tray.presentation.settings.transfer_editor import TransferEditor
from agents_tray.presentation.sheets.sheet_step import SheetStep, path
from agents_tray.presentation.sheets.sheet_view_model import SheetViewModel
from agents_tray.presentation.texts import Texts


class TransferStep(IntEnum):
    TARGET = 0
    CHOOSE = 1
    REVIEW = 2
    DONE = 3


class TransferSheet(SheetViewModel):
    def __init__(self, transfer: TransferEditor, texts: Texts) -> None:
        super().__init__(texts)
        self._transfer = transfer
        self._step = TransferStep.TARGET
        self._unwatch = transfer.watch_all(lambda _: self.raise_frame())

    @property
    def transfer(self) -> TransferEditor:
        return self._transfer

    @property
    def step(self) -> TransferStep:
        return self._step

    @property
    def is_result_step(self) -> bool:
        """Review or Done: the changes listed, or what the copy did."""
        return self._step >= TransferStep.REVIEW

    @property
    def id(self) -> str:
        return "transfer"

    @property
    def title(self) -> str:
        return self._transfer.title

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        t = self.t
        return path(
            (
                ("Target", t.sheet_step_target),
                ("Choose", t.sheet_step_choose),
                ("Review", t.sheet_step_review),
                ("Done", t.sheet_step_done),
            ),
            self._step,
        )

    @property
    def can_go_back(self) -> bool:
        """Back from Choose and Review, and from Done after a refusal (the copy can be tried again)."""
        transfer = self._transfer
        if transfer.busy:
            return False
        return self._step in (TransferStep.CHOOSE, TransferStep.REVIEW) or (
            self._step == TransferStep.DONE and not transfer.has_done
        )

    @property
    def primary_text(self) -> str | None:
        if self._step in (TransferStep.TARGET, TransferStep.CHOOSE):
            return self.t.next
        return self.t.transfer_apply if self._step == TransferStep.REVIEW else None

    @property
    def primary_id(self) -> str:
        return "transfer-form-apply" if self._step == TransferStep.REVIEW else "sheet-next"

    @property
    def can_primary(self) -> bool:
        transfer = self._transfer
        if self._step == TransferStep.TARGET:
            return transfer.selected_target is not None
        if self._step == TransferStep.CHOOSE:
            return not transfer.busy and len(transfer.chosen) > 0
        return transfer.can_apply

    @property
    def close_text(self) -> str:
        return self._transfer.close_text

    @property
    def busy_text(self) -> str | None:
        if not self._transfer.busy:
            return None
        return self.t.sheet_working if self._step == TransferStep.DONE else self.t.sheet_reading

    def _primary(self) -> None:
        if self._step == TransferStep.REVIEW:
            self._go_to(TransferStep.DONE)
            self._transfer.apply()
            return
        self._go_to(TransferStep(self._step + 1))

    def _back(self) -> None:
        self._go_to(TransferStep.REVIEW if self._step == TransferStep.DONE else TransferStep(self._step - 1))

    def _on_closing(self) -> None:
        self._unwatch()
        self._transfer.cancel()

    def _go_to(self, step: TransferStep) -> None:
        self._step = step
        self.changed("step")
        self.raise_frame()
