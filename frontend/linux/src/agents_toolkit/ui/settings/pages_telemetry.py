"""Settings › Agents › Telemetry (WinUI/Components/Settings/SettingsView.xaml, Telemetry): the agent select, then its
switches, ticked = off at launch (the default). The Antigravity CLI keeps its choice with the account, so a note says
where instead."""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_toolkit.presentation.settings.rows import TelemetryRow
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.settings.controls import Binder, Check, Select, check_button
from agents_toolkit.ui.settings.layout import (
    SECTION_MARGIN,
    SELECT_WIDTH,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    caption,
    field_row,
    match_label,
    set_match,
    spaced,
    table,
)
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_SWITCH_SPACING = 10


class TelemetryPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.launch_agent_options,
            lambda: model.selected_launch_agent,
            model.choose_launch_agent,
            name="telemetry-agent",
            width=SELECT_WIDTH,
        )
        self._field = spaced(match_label("at-body"), SECTION_MARGIN)
        self._rows = vbox(0)
        self._rows.set_name("telemetry-switches")
        self._help = caption(TABLE_HELP_MARGIN, name="telemetry-help")
        self._table = vbox(0, table(self._rows), self._help)
        self._note = caption(TABLE_HELP_MARGIN, name="telemetry-note")
        for child in (field_row(self._agent_field, self._agent.widget), self._field, self._table, self._note):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("launch_agent_options", "selected_launch_agent"), self._agent.refresh)
        binder.watch(model, "telemetry_rows", self._rebuild)
        binder.watch(model, ("has_telemetry_rows", "has_telemetry_note", "telemetry_note"), self._show)
        binder.watch(model, "highlight", lambda: set_match(self._field, model.highlight.telemetry))

    def _texts(self) -> None:
        t = self._model.t
        self._agent_field.set_label(t.agent_field)
        self._field.set_label(t.telemetry_field)
        self._help.set_label(t.telemetry_help)

    def _rebuild(self) -> None:
        model = self._model
        fill(self._rows, [_telemetry_row(item, model.toggle_telemetry) for item in model.telemetry_rows])

    def _show(self) -> None:
        model = self._model
        self._table.set_visible(model.has_telemetry_rows)
        self._note.set_visible(model.has_telemetry_note)
        self._note.set_label(model.telemetry_note)


def _telemetry_row(item: TelemetryRow, toggle: Callable[[str], None]) -> Gtk.Widget:
    """A switch: the check (`off`), what it turns off, and what the tray passes for it under that."""
    switch_id = item.id
    off = check_button("off")
    Check(off, lambda: item.is_off, lambda: toggle(switch_id))
    text = label(item.label, "at-body", wrap=True)
    setting = label(item.setting, "at-caption", "at-tertiary")
    texts = vbox(0, text, setting)
    texts.set_hexpand(True)
    widget = spaced(hbox(_SWITCH_SPACING, off, texts), TABLE_CELL_PADDING)
    widget.set_name(f"telemetry:{item.id}")
    return tag_model(widget, item)
