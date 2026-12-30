"""The launch configuration's row editors, kept across refreshes so typing never rebuilds them
(UI/Components/Settings/ViewModels/Editors/FlagRowEditor.cs, EnvRowEditor.cs).

Each is a view model of its own: the view binds its controls to the properties (watching `changed` names equal to
them) and calls the methods; every edit reports to the page, which drafts the configuration.
"""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.domain.known_flags import FlagKind, FlagSpec
from agents_toolkit.domain.text import trim
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_support import NotifyingModel
from agents_toolkit.protocol.models import EnvVariable, LaunchArgument


class FlagRowEditor(NotifyingModel):
    """A flag of the configuration being edited: a known flag shows its name, its help and the editor its kind takes
    (none for a switch, a select for choices, a text box for a value); an "other" flag has its name in a text box too.
    Every edit reports to the page (`changed` callback), which drafts the configuration."""

    def __init__(
        self,
        spec: FlagSpec | None,
        flag: str,
        value: str | None,
        help_text: str,
        danger_text: str,
        on_change: Callable[[], None],
        select: Callable[[FlagRowEditor], None],
    ) -> None:
        super().__init__()
        self._spec = spec
        self._flag = flag
        self._value = value or ""
        self._help = help_text
        self._danger_text = danger_text if spec is not None and spec.dangerous else ""
        self._on_change = on_change
        self._select = select
        self._choices = tuple(SelectOption(choice, choice) for choice in spec.choices) if spec is not None else ()
        self._is_selected = False

    @property
    def spec(self) -> FlagSpec | None:
        return self._spec

    @property
    def is_custom(self) -> bool:
        return self._spec is None

    @property
    def is_known(self) -> bool:
        return not self.is_custom

    @property
    def is_switch(self) -> bool:
        return self._spec is not None and self._spec.kind == FlagKind.SWITCH

    @property
    def is_choice(self) -> bool:
        return self._spec is not None and self._spec.kind == FlagKind.CHOICE

    @property
    def is_text(self) -> bool:
        return not self.is_switch and not self.is_choice

    @property
    def is_dangerous(self) -> bool:
        return len(self._danger_text) > 0

    @property
    def help(self) -> str:
        return self._help

    @property
    def danger_text(self) -> str:
        return self._danger_text

    @property
    def tip(self) -> str:
        return f"{self._help} ({self._danger_text})" if self.is_dangerous else self._help

    @property
    def choices(self) -> tuple[SelectOption[str], ...]:
        return self._choices

    @property
    def selected_choice(self) -> str | None:
        return self._value if any(choice.value == self._value for choice in self._choices) else None

    @property
    def flag(self) -> str:
        return self._flag

    @flag.setter
    def flag(self, value: str) -> None:
        if self._set("flag", trim(value)):
            self._on_change()

    @property
    def value(self) -> str:
        return self._value

    @value.setter
    def value(self, value: str) -> None:
        if self._set("value", value):
            self.changed("selected_choice")
            self._on_change()

    @property
    def is_selected(self) -> bool:
        return self._is_selected

    @is_selected.setter
    def is_selected(self, value: bool) -> None:
        self._set("is_selected", value)

    def choose_value(self, choice: str) -> None:
        """The choices' select (C#: ChooseValueCommand)."""
        self.value = choice

    def select(self) -> None:
        """A tap on the row: the toolbar (−, ↑, ↓) acts on it."""
        self._select(self)

    def to_argument(self) -> LaunchArgument:
        return LaunchArgument(flag=self._flag, value=None if self.is_switch or not self._value else self._value)


class EnvRowEditor(NotifyingModel):
    """A variable of the configuration being edited: a known one shows its name and help, another one a name box too."""

    def __init__(
        self,
        is_known: bool,
        name: str,
        value: str,
        help_text: str,
        on_change: Callable[[], None],
        select: Callable[[EnvRowEditor], None],
    ) -> None:
        super().__init__()
        self._is_known = is_known
        self._name = name
        self._value = value
        self._help = help_text
        self._on_change = on_change
        self._select = select
        self._is_selected = False

    @property
    def is_known(self) -> bool:
        return self._is_known

    @property
    def is_custom(self) -> bool:
        return not self._is_known

    @property
    def help(self) -> str:
        return self._help

    @property
    def name(self) -> str:
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        if self._set("name", trim(value)):
            self._on_change()

    @property
    def value(self) -> str:
        return self._value

    @value.setter
    def value(self, value: str) -> None:
        if self._set("value", value):
            self._on_change()

    @property
    def is_selected(self) -> bool:
        return self._is_selected

    @is_selected.setter
    def is_selected(self, value: bool) -> None:
        self._set("is_selected", value)

    def select(self) -> None:
        """A tap on the row: − acts on it."""
        self._select(self)

    def to_variable(self) -> EnvVariable:
        return EnvVariable(name=self._name, value=self._value)
