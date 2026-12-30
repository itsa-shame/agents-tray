"""The launch configurations page, like an IDE's run configurations (UI/Components/Settings/SettingsView.xaml,
Launch configurations).

The agent select, the table of its configurations ("without configuration" first; the radio drafts the one "New agent"
uses; "+" makes a new one and ✎ or a double click edits one in its sheet, configuration_sheet.py; − removes, ⧉ copies),
the agent's subscriptions each with the configuration it starts with, and the agent's telemetry switches.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.rows import (
    LaunchConfigRow,
    SubscriptionConfigRow,
    TelemetryRow,
)
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Binder, Check, DoubleTap, RadioGroup, Select, check_button, on_every_tap
from agents_toolkit.ui.settings.layout import (
    ARGUMENTS_COLUMN,
    SECTION_MARGIN,
    SELECT_WIDTH,
    SHOWN_COLUMN,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    Header,
    caption,
    cell,
    cell_label,
    field_row,
    match_caption,
    match_label,
    row,
    set_match,
    spaced,
    table,
    table_line,
    toolbar,
)
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_NAME_MAX_LENGTH = 40
_TRAY_VARIABLE_SPACING = 10
_SWITCH_VALUE = "—"


class ConfigurationsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._subscription_items: dict[str, SubscriptionConfigRow] = {}
        self._subscription_lines: tuple[_SubscriptionLine, ...] = ()
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.launch_agent_options,
            lambda: model.selected_launch_agent,
            model.choose_launch_agent,
            name="configurations-agent",
            width=SELECT_WIDTH,
        )
        self._table_label = spaced(match_label("at-body"), TABLE_LABEL_MARGIN)
        self._add = CardButton(ButtonKind.ICON, icon=icons.PLUS, on_click=model.add_config, name="configurations-add")
        self._remove = CardButton(
            ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_config, name="configurations-remove"
        )
        self._copy = CardButton(
            ButtonKind.ICON, icon=icons.COPY, on_click=model.copy_config, name="configurations-copy"
        )
        self._edit = CardButton(
            ButtonKind.ICON, icon=icons.RENAME, on_click=self._edit_selected, name="configurations-edit"
        )
        self._taps = DoubleTap()
        self._header = Header((SHOWN_COLUMN, None, ARGUMENTS_COLUMN))
        self._rows = vbox(0)
        self._rows.set_name("configurations-rows")
        self._help = match_caption(TABLE_HELP_MARGIN, "configurations-help")
        configurations = table(
            toolbar(self._add, self._remove, self._copy, self._edit),
            table_line(),
            self._header.widget,
            table_line(),
            self._rows,
        )
        for child in (
            field_row(self._agent_field, self._agent.widget),
            self._table_label,
            configurations,
            self._help,
            self._build_subscriptions(),
            self._build_telemetry(),
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("launch_agent_options", "selected_launch_agent"), self._agent.refresh)
        binder.watch(model, "config_rows", self._rebuild_configs)
        binder.watch(model, "subscription_config_rows", self._rebuild_subscriptions)
        binder.watch(model, "telemetry_rows", self._rebuild_telemetry)
        binder.watch(model, ("has_telemetry_rows", "has_telemetry_note", "telemetry_note"), self._show_telemetry)
        binder.watch(model, ("can_remove_config", "can_edit_config", "has_subscription_config_rows"), self._show_state)
        binder.watch(model, "highlight", self._marks)

    def _build_subscriptions(self) -> Gtk.Widget:
        """The agent's subscriptions: each starts with its own configuration or the agent's default."""
        self._subscriptions_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._subscription_rows = vbox(0)
        self._subscription_rows.set_name("configurations-subscriptions")
        self._subscriptions_help = caption(TABLE_HELP_MARGIN)
        self._subscriptions = vbox(
            0, self._subscriptions_label, table(self._subscription_rows), self._subscriptions_help
        )
        return self._subscriptions

    def _build_telemetry(self) -> Gtk.Widget:
        """The agent's telemetry switches, ticked = off at launch; for the Antigravity CLI a note instead."""
        self._telemetry_label = spaced(label("", "at-body"), SECTION_MARGIN)
        self._telemetry_rows = vbox(0)
        self._telemetry_rows.set_name("configurations-telemetry")
        self._telemetry_help = caption(TABLE_HELP_MARGIN, name="configurations-telemetry-help")
        self._telemetry_table = vbox(0, table(self._telemetry_rows), self._telemetry_help)
        self._telemetry_note = caption(TABLE_HELP_MARGIN, name="configurations-telemetry-note")
        return vbox(0, self._telemetry_label, self._telemetry_table, self._telemetry_note)

    def _texts(self) -> None:
        t = self._model.t
        self._agent_field.set_label(t.agent_field)
        self._table_label.set_label(t.configurations_field)
        self._add.set_tooltip_text(t.add_configuration)
        self._remove.set_tooltip_text(t.remove_configuration)
        self._copy.set_tooltip_text(t.copy_configuration)
        self._edit.set_tooltip_text(t.edit_configuration)
        self._header.set_texts(t.column_default, t.column_name, t.column_arguments)
        self._help.set_label(t.configurations_help)
        self._subscriptions_label.set_label(t.subscriptions_field)
        self._subscriptions_help.set_label(t.subscriptions_config_help)

    def _show_state(self) -> None:
        model = self._model
        self._remove.set_sensitive(model.can_remove_config)
        self._copy.set_sensitive(model.can_remove_config)
        self._edit.set_sensitive(model.can_edit_config)
        self._subscriptions.set_visible(model.has_subscription_config_rows)

    def _edit_selected(self) -> None:
        """✎: the selected configuration's sheet."""
        self._model.edit_config()

    def _marks(self) -> None:
        on = self._model.highlight.configurations
        set_match(self._table_label, on)
        set_match(self._help, on)

    # The configurations' table.

    def _rebuild_configs(self) -> None:
        group = RadioGroup()
        fill(self._rows, [self._config_row(item, group) for item in self._model.config_rows])

    def _config_row(self, item: LaunchConfigRow, group: RadioGroup) -> Gtk.Widget:
        model = self._model
        config_id = item.id
        radio = check_button("default")
        Check(radio, lambda: item.is_default, lambda: model.choose_config(config_id), group)
        name = cell_label(*(("at-secondary",) if item.is_none else ()))
        name.set_label(item.name)
        arguments = cell_label("at-secondary")
        arguments.set_label(item.arguments)

        def select() -> None:
            model.select_config(config_id)

        def tap() -> None:
            # A double click opens the configuration's sheet ("No configuration" has none).
            if self._taps.is_double(item.key) and config_id is not None:
                model.edit_config(config_id)
            else:
                select()

        name_cell = cell(name, None, "name")
        on_every_tap(name_cell, tap)
        widget = row(
            [
                cell(radio, SHOWN_COLUMN),
                name_cell,
                cell(arguments, ARGUMENTS_COLUMN, "arguments", select),
            ],
            selected=item.is_selected,
            name=f"config:{item.key}",
        )
        return tag_model(widget, item)

    def _rebuild_subscriptions(self) -> None:
        """The subscriptions' rows. The same subscriptions keep their rows and only show the new values: a choice
        replaces the view model's rows, and a select is not torn down from inside its own choice."""
        items = self._model.subscription_config_rows
        self._subscription_items = {item.id: item for item in items}
        if tuple(item.id for item in items) == tuple(line.account for line in self._subscription_lines):
            for line in self._subscription_lines:
                line.show(self._subscription_items[line.account])
            return
        self._subscription_lines = tuple(
            _SubscriptionLine(item, self._subscription_item, self._model.choose_subscription_config) for item in items
        )
        fill(self._subscription_rows, [line.widget for line in self._subscription_lines])

    def _subscription_item(self, account: str) -> SubscriptionConfigRow | None:
        return self._subscription_items.get(account)

    # The agent's telemetry.

    def _rebuild_telemetry(self) -> None:
        model = self._model
        fill(self._telemetry_rows, [_telemetry_row(item, model.toggle_telemetry) for item in model.telemetry_rows])

    def _show_telemetry(self) -> None:
        model = self._model
        self._telemetry_table.set_visible(model.has_telemetry_rows)
        self._telemetry_note.set_visible(model.has_telemetry_note)
        self._telemetry_note.set_label(model.telemetry_note)


class _SubscriptionLine:
    """A subscription of the agent and the configuration it starts with (its select reads the current row)."""

    def __init__(
        self,
        item: SubscriptionConfigRow,
        current: Callable[[str], SubscriptionConfigRow | None],
        choose: Callable[[str], None],
    ) -> None:
        self.account = item.id

        def options() -> tuple[SelectOption[str], ...]:
            shown = current(self.account)
            return shown.options if shown is not None else ()

        def selected() -> str | None:
            shown = current(self.account)
            return shown.selected if shown is not None else None

        self._name = label(item.name, "at-body")
        self._name.set_hexpand(True)
        self._name.set_valign(Gtk.Align.CENTER)
        self._choice = Select(options, selected, choose, name="choice", width=SELECT_WIDTH)
        self.widget = spaced(hbox(0, self._name, self._choice.widget), TABLE_CELL_PADDING)
        self.widget.set_name(f"subscription-config:{item.id}")
        tag_model(self.widget, item)

    def show(self, item: SubscriptionConfigRow) -> None:
        """The same subscription's new row: the line stays, the item it shows (and the engine reads) is the new one."""
        tag_model(self.widget, item)
        self._name.set_label(item.name)
        self._choice.refresh()


def _telemetry_row(item: TelemetryRow, toggle: Callable[[str], None]) -> Gtk.Widget:
    """A switch: the check (`off`), what it turns off, and what the tray passes for it under that."""
    switch_id = item.id
    off = check_button("off")
    Check(off, lambda: item.is_off, lambda: toggle(switch_id))
    text = label(item.label, "at-body", wrap=True)
    setting = label(item.setting, "at-caption", "at-tertiary")
    texts = vbox(0, text, setting)
    texts.set_hexpand(True)
    widget = spaced(hbox(_TRAY_VARIABLE_SPACING, off, texts), TABLE_CELL_PADDING)
    widget.set_name(f"telemetry:{item.id}")
    return tag_model(widget, item)
