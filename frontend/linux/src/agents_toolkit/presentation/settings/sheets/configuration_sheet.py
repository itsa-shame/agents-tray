"""A launch configuration in a sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/Sheets/ConfigurationSheetViewModel.cs): Start (a new one: empty or one of the agent's
presets, then its name; an edited one: its name), Flags, Variables, Check (the command line it adds, its problems, what
the tray sets itself). The editors are the settings' own and draft every change as the page did; Cancel takes the draft
back to what it was when the sheet opened, Add / Done keeps it (OK / Apply save it). An edited configuration's steps
can be visited in any order; a new one's are walked with Back and Next."""

from __future__ import annotations

from collections.abc import Callable, Sequence
from dataclasses import dataclass
from enum import IntEnum

from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.sheets.sheet_step import SheetStep, path
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts


class ConfigStep(IntEnum):
    START = 0
    FLAGS = 1
    VARIABLES = 2
    CHECK = 3


_KEYS = ("Start", "Flags", "Variables", "Check")


@dataclass(frozen=True, slots=True)
class ConfigStartRow:
    """A start of a new configuration: "Empty", or one of the agent's presets with the flags it brings."""

    value: str
    text: str
    is_checked: bool

    @property
    def id(self) -> str:
        """`config-start:empty` or `config-start:<preset id>` (docs/testing/harness/ui-ids.md)."""
        return "config-start:" + self.value.lstrip("\x01")


class ConfigurationSheet(SheetViewModel):
    def __init__(
        self,
        texts: Texts,
        starts: Sequence[SelectOption[str]],
        start: str | None,
        start_from: Callable[[str], None],
        restore: Callable[[], None],
        name: Callable[[], str],
    ) -> None:
        """`starts`: a new one's starts (value: the empty one's marker or a preset's id), empty for an edited one;
        `start`: the start picked as the sheet opens, None for an edited one; `start_from` replaces the drafted new
        configuration with one from another start; `restore` takes the draft back; `name`: the name as typed."""
        super().__init__(texts)
        self._is_new = start is not None
        self._starts = tuple(starts)
        self._start = start
        self._start_from = start_from
        self._restore = restore
        self._name = name
        self._step = ConfigStep.START
        self._kept = False

    @property
    def is_new(self) -> bool:
        """A new configuration (Add), or one that exists (Done)."""
        return self._is_new

    @property
    def step(self) -> ConfigStep:
        return self._step

    @property
    def start_rows(self) -> tuple[ConfigStartRow, ...]:
        """A new one's starts; the picked one is checked."""
        return tuple(ConfigStartRow(option.value, option.text, option.value == self._start) for option in self._starts)

    @property
    def id(self) -> str:
        return "config"

    @property
    def title(self) -> str:
        t = self.t
        return t.new_configuration_title if self._is_new else t.format_with(t.edit_configuration_title, self._name())

    @property
    def steps(self) -> tuple[SheetStep, ...]:
        t = self.t
        names = (
            t.config_step_start if self._is_new else t.config_step_name,
            t.config_step_flags,
            t.config_step_variables,
            t.config_step_check,
        )
        return path(tuple(zip(_KEYS, names, strict=True)), self._step, can_go=not self._is_new)

    @property
    def can_go_back(self) -> bool:
        return self._step > ConfigStep.START

    @property
    def primary_text(self) -> str | None:
        if self._step != ConfigStep.CHECK:
            return self.t.next
        return self.t.config_add if self._is_new else self.t.config_done

    @property
    def primary_id(self) -> str:
        return "config-done" if self._step == ConfigStep.CHECK else "sheet-next"

    @property
    def can_primary(self) -> bool:
        """A name is needed to go on; Add / Done keeps the configuration even with problems (they show on Check)."""
        return self._step == ConfigStep.CHECK or len(self._name().strip()) > 0

    def refresh(self) -> None:
        """The configuration changed in the settings (a name typed, a flag added): the frame follows."""
        self.raise_frame()

    def choose_start(self, value: str) -> None:
        if not self._is_new or value == self._start:
            return
        self._start = value
        self._start_from(value)
        self.changed("start_rows")
        self.raise_frame()

    def go(self, key: str) -> None:
        if not self._is_new and key in _KEYS:
            self._go_to(ConfigStep(_KEYS.index(key)))

    def _primary(self) -> None:
        if self._step != ConfigStep.CHECK:
            self._go_to(ConfigStep(self._step + 1))
            return
        self._kept = True
        self.close()

    def _back(self) -> None:
        self._go_to(ConfigStep(self._step - 1))

    def _on_closing(self) -> None:
        if not self._kept:
            self._restore()

    def _on_texts(self) -> None:
        self.changed("start_rows")

    def _go_to(self, step: ConfigStep) -> None:
        self._step = step
        self.changed("step")
        self.raise_frame()
