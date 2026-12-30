"""The machine select of the Subscriptions and Installations pages (docs/remote-agents/ui.md, The machine select; the
Windows client's SettingsView.xaml): "This computer (host)", then each server, shown once a server is stored, and under
it a caution note while the chosen server is not connected."""

from __future__ import annotations

from collections.abc import Callable, Sequence

from gi.repository import Gtk

from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.ui.settings.controls import Select
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, SELECT_WIDTH, caption, field_row
from agents_toolkit.ui.widgets import label, vbox


class MachineSelect:
    """`widget` holds the select (`<prefix>-machine`, options by machine id) and the note (`<prefix>-machine-note`)."""

    def __init__(
        self,
        prefix: str,
        options: Callable[[], Sequence[SelectOption[str]]],
        selected: Callable[[], str],
        choose: Callable[[str], None],
    ) -> None:
        self._field = label("", "at-body")
        self._select = Select(options, selected, choose, name=f"{prefix}-machine", width=SELECT_WIDTH)
        self._row = field_row(self._field, self._select.widget)
        self._note = caption(EDITOR_MARGIN, "at-caution", name=f"{prefix}-machine-note")
        self.widget: Gtk.Box = vbox(0, self._row, self._note)

    def set_texts(self, field: str) -> None:
        self._field.set_label(field)

    def refresh(self) -> None:
        self._select.refresh()

    def show(self, shown: bool, note: str) -> None:
        """The select while a server is stored; the note while the chosen server is not connected."""
        self._row.set_visible(shown)
        self._note.set_label(note)
        self._note.set_visible(shown and bool(note))
