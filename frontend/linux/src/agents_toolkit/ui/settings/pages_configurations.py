"""The launch configurations page, like an IDE's run configurations (UI/Components/Settings/SettingsView.xaml,
Launch configurations).

The agent select, the subscription select ("All subscriptions" first: the agent's default), and the table of the
agent's configurations ("without configuration" first; the radio drafts the one "New agent" uses there; "+" makes a new
one and ✎ or a double click edits one in its sheet, configuration_sheet.py; − removes, ⧉ copies).
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.rows import LaunchConfigRow
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Binder, Check, DoubleTap, RadioGroup, Select, check_button, on_every_tap
from agents_toolkit.ui.settings.layout import (
    ARGUMENTS_COLUMN,
    SELECT_WIDTH,
    SHOWN_COLUMN,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    Header,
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
from agents_toolkit.ui.widgets import fill, label, vbox


class ConfigurationsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.launch_agent_options,
            lambda: model.selected_launch_agent,
            model.choose_launch_agent,
            name="configurations-agent",
            width=SELECT_WIDTH,
        )
        self._scope_field = label("", "at-body")
        self._scope = Select(
            lambda: model.config_scope_options,
            lambda: model.selected_config_scope,
            model.choose_config_scope,
            name="configurations-scope",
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
            field_row(self._scope_field, self._scope.widget),
            self._table_label,
            configurations,
            self._help,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("launch_agent_options", "selected_launch_agent"), self._agent.refresh)
        binder.watch(model, "config_rows", self._rebuild_configs)
        binder.watch(model, ("config_scope_options", "selected_config_scope"), self._scope.refresh)
        binder.watch(model, ("t", "config_choice_column", "config_table_help"), self._show_scope)
        binder.watch(model, ("can_remove_config", "can_edit_config"), self._show_state)
        binder.watch(model, "highlight", self._marks)

    def _texts(self) -> None:
        t = self._model.t
        self._agent_field.set_label(t.agent_field)
        self._scope_field.set_label(t.method_scope_field)
        self._table_label.set_label(t.configurations_field)
        self._add.set_tooltip_text(t.add_configuration)
        self._remove.set_tooltip_text(t.remove_configuration)
        self._copy.set_tooltip_text(t.copy_configuration)
        self._edit.set_tooltip_text(t.edit_configuration)

    def _show_scope(self) -> None:
        t = self._model.t
        self._header.set_texts(self._model.config_choice_column, t.column_name, t.column_arguments)
        self._help.set_label(self._model.config_table_help)

    def _show_state(self) -> None:
        model = self._model
        self._remove.set_sensitive(model.can_remove_config)
        self._copy.set_sensitive(model.can_remove_config)
        self._edit.set_sensitive(model.can_edit_config)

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
            if self._taps.is_double(item.key) and not item.is_none:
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
