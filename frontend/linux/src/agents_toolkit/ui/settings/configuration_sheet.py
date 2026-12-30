"""A launch configuration's sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/Sheets/ConfigurationSheet.xaml): Start (a new one's starts `config-start:<id>`, then the name),
Flags (a picker adds a known flag or another one; − ↑ ↓), Variables (a picker adds a known or another one; −), Check
(the command line it adds, its problems, what the tray itself sets, read-only). The editors are the settings' own: the
flag and variable rows bind to editors that live across refreshes, so typing never rebuilds a row. The frame
(sheet_frame.py) has the title, the path and the buttons."""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.domain.text import trim
from agents_toolkit.presentation.settings.row_editors import EnvRowEditor, FlagRowEditor
from agents_toolkit.presentation.settings.rows import TrayVariableRow
from agents_toolkit.presentation.settings.sheets.configuration_sheet import (
    ConfigStartRow,
    ConfigStep,
    ConfigurationSheet,
)
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import (
    Binder,
    Check,
    RadioGroup,
    Select,
    TextField,
    check_button,
    on_activate,
    text_box,
)
from agents_toolkit.ui.settings.layout import (
    ADD_PICKER_LIST_CHARS,
    ADD_PICKER_WIDTH,
    EDITOR_MARGIN,
    FIELD_LABEL_MARGIN,
    FLAG_COLUMN,
    SECTION_MARGIN,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    caption,
    cell,
    cell_label,
    row,
    spaced,
    table,
    table_line,
    toggle_class,
    toolbar,
)
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_NAME_MAX_LENGTH = 40
_TRAY_VARIABLE_SPACING = 10
_SWITCH_VALUE = "—"


class ConfigurationSheetView:
    def __init__(self, sheet: ConfigurationSheet, model: SettingsViewModel, binder: Binder) -> None:
        self._sheet = sheet
        self._model = model
        self._flag_binder = binder.child()
        self._env_binder = binder.child()
        t = model.t
        self._start = self._build_start(t.config_start_field, t.config_name_field)
        self._flags = self._build_flags()
        self._variables = self._build_variables()
        self._check = self._build_check(t.tray_variables_field, t.tray_variables_help)
        content = vbox(0, self._start, self._flags, self._variables, self._check)
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        self._arguments_label.set_label(t.arguments_field)
        self._add_flag.set_placeholder(t.add_flag)
        self._remove_flag.set_tooltip_text(t.remove_row)
        self._flag_up.set_tooltip_text(t.move_up)
        self._flag_down.set_tooltip_text(t.move_down)
        self._environment_label.set_label(t.environment_field)
        self._add_variable.set_placeholder(t.add_variable)
        self._remove_variable.set_tooltip_text(t.remove_row)
        binder.watch(sheet, "step", self._show_step)
        binder.watch(sheet, "start_rows", self._rebuild_starts)
        binder.watch(model, "config_name", self._name_field.refresh)
        binder.watch(model, "flag_options", self._add_flag.refresh)
        binder.watch(model, "env_options", self._add_variable.refresh)
        binder.watch(model, "flag_rows", self._rebuild_flags)
        binder.watch(model, "env_rows", self._rebuild_variables)
        binder.watch(model, "tray_variable_rows", self._rebuild_tray_variables)
        binder.watch(
            model,
            (
                "has_flag_rows",
                "has_env_rows",
                "can_remove_flag",
                "can_remove_variable",
                "config_preview",
                "config_problems",
                "has_config_problems",
            ),
            self._show_state,
        )

    def _build_start(self, start_field: str, name_field: str) -> Gtk.Widget:
        """A new one's starts (an empty one or a preset with its flags), then the name; an edited one's name only."""
        self._starts_label = spaced(label(start_field, "at-body"), FIELD_LABEL_MARGIN)
        self._starts = vbox(0)
        self._starts.set_name("config-starts")
        self._name_label = spaced(label(name_field, "at-body"), FIELD_LABEL_MARGIN)
        self._name = text_box("config-name", _NAME_MAX_LENGTH)
        self._name_field = TextField(self._name, lambda: self._model.config_name, self._put_name)
        on_activate(self._name, self._sheet.primary)
        return vbox(0, self._starts_label, self._starts, self._name_label, self._name)

    def _build_flags(self) -> Gtk.Widget:
        model = self._model
        self._arguments_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._add_flag = Select(
            lambda: model.flag_options,
            lambda: None,
            model.add_flag,
            name="config-add-flag",
            width=ADD_PICKER_WIDTH,
            list_chars=ADD_PICKER_LIST_CHARS,
        )
        self._remove_flag = CardButton(ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_flag)
        self._flag_up = CardButton(ButtonKind.ICON, icon=icons.ARROW_UP, on_click=model.move_flag_up)
        self._flag_down = CardButton(ButtonKind.ICON, icon=icons.ARROW_DOWN, on_click=model.move_flag_down)
        self._flag_line = table_line()
        self._flag_rows = vbox(0)
        flags = table(
            toolbar(self._add_flag.widget, self._remove_flag, self._flag_up, self._flag_down),
            self._flag_line,
            self._flag_rows,
        )
        return vbox(0, self._arguments_label, flags)

    def _build_variables(self) -> Gtk.Widget:
        model = self._model
        self._environment_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._add_variable = Select(
            lambda: model.env_options,
            lambda: None,
            model.add_variable,
            name="config-add-variable",
            width=ADD_PICKER_WIDTH,
            list_chars=ADD_PICKER_LIST_CHARS,
        )
        self._remove_variable = CardButton(
            ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_variable, name="config-remove-variable"
        )
        self._env_line = table_line()
        self._env_rows = vbox(0)
        variables = table(toolbar(self._add_variable.widget, self._remove_variable), self._env_line, self._env_rows)
        return vbox(0, self._environment_label, variables)

    def _build_check(self, tray_field: str, tray_help: str) -> Gtk.Widget:
        """The command line it adds, its problems, and what the tray itself sets in the agent's process."""
        self._preview = caption(TABLE_HELP_MARGIN, name="config-preview")
        self._problems = caption(EDITOR_MARGIN, "at-critical", name="config-problems")
        tray_label = spaced(label(tray_field, "at-body"), SECTION_MARGIN)
        self._tray_rows = vbox(0)
        self._tray_rows.set_name("configurations-tray-variables")
        help_text = caption(TABLE_HELP_MARGIN)
        help_text.set_label(tray_help)
        return vbox(0, self._preview, self._problems, tray_label, table(self._tray_rows), help_text)

    def _show_step(self) -> None:
        step = self._sheet.step
        self._start.set_visible(step == ConfigStep.START)
        self._flags.set_visible(step == ConfigStep.FLAGS)
        self._variables.set_visible(step == ConfigStep.VARIABLES)
        self._check.set_visible(step == ConfigStep.CHECK)
        self._starts_label.set_visible(self._sheet.is_new)
        self._starts.set_visible(self._sheet.is_new)

    def _show_state(self) -> None:
        model = self._model
        self._flag_line.set_visible(model.has_flag_rows)
        for button in (self._remove_flag, self._flag_up, self._flag_down):
            button.set_sensitive(model.can_remove_flag)
        self._env_line.set_visible(model.has_env_rows)
        self._remove_variable.set_sensitive(model.can_remove_variable)
        self._preview.set_label(model.config_preview)
        self._problems.set_label(model.config_problems)
        self._problems.set_visible(model.has_config_problems)

    def _put_name(self, text: str) -> None:
        self._model.config_name = text

    def _rebuild_starts(self) -> None:
        group = RadioGroup()
        fill(self._starts, [self._start_row(item, group) for item in self._sheet.start_rows])

    def _start_row(self, item: ConfigStartRow, group: RadioGroup) -> Gtk.Widget:
        value = item.value
        button = check_button(item.id, item.text)
        Check(button, lambda: item.is_checked, lambda: self._sheet.choose_start(value), group)
        return tag_model(button, item)

    def _rebuild_flags(self) -> None:
        self._flag_binder.release()
        fill(self._flag_rows, [self._flag_row(editor) for editor in self._model.flag_rows])

    def _flag_row(self, editor: FlagRowEditor) -> Gtk.Widget:
        """A flag: its name (a box for another flag), then its value: — for a switch, a select for choices, a box."""
        binder = self._flag_binder
        if editor.is_known:
            flag = cell_label()
            flag.set_label(editor.flag)
            toggle_class(flag, "at-caution", editor.is_dangerous)
            flag_widget: Gtk.Widget = flag
        else:
            flag_box = text_box()

            def put_flag(text: str) -> None:
                editor.flag = text

            flag_field = TextField(flag_box, lambda: editor.flag, put_flag, trim)
            binder.watch(editor, "flag", flag_field.refresh)
            flag_widget = flag_box
        widget = row(
            [cell(flag_widget, FLAG_COLUMN, on_tap=editor.select), cell(self._flag_value(editor))],
            tooltip=editor.tip or None,
            hover=False,
        )
        binder.watch(editor, "is_selected", lambda: toggle_class(widget, "at-selected", editor.is_selected))
        return widget

    def _flag_value(self, editor: FlagRowEditor) -> Gtk.Widget:
        if editor.is_switch:
            dash = cell_label("at-tertiary")
            dash.set_label(_SWITCH_VALUE)
            return dash
        if editor.is_choice:
            select = Select(lambda: editor.choices, lambda: editor.selected_choice, editor.choose_value)
            self._flag_binder.watch(editor, ("value", "selected_choice"), select.refresh)
            return select.widget
        value_box = text_box()

        def put_value(text: str) -> None:
            editor.value = text

        value_field = TextField(value_box, lambda: editor.value, put_value)
        self._flag_binder.watch(editor, "value", value_field.refresh)
        return value_box

    def _rebuild_variables(self) -> None:
        self._env_binder.release()
        fill(self._env_rows, [self._env_row(editor) for editor in self._model.env_rows])

    def _env_row(self, editor: EnvRowEditor) -> Gtk.Widget:
        """A variable: its name (a box for another one) and its value; the row's id follows a typed name."""
        binder = self._env_binder
        if editor.is_known:
            name = cell_label()
            name.set_label(editor.name)
            name_widget: Gtk.Widget = name
        else:
            name_box = text_box()

            def put_name(text: str) -> None:
                editor.name = text

            name_field = TextField(name_box, lambda: editor.name, put_name, trim)
            binder.watch(editor, "name", name_field.refresh)
            name_widget = name_box
        value_box = text_box("value")

        def put_value(text: str) -> None:
            editor.value = text

        value_field = TextField(value_box, lambda: editor.value, put_value)
        widget = tag_model(
            row(
                [cell(name_widget, FLAG_COLUMN, on_tap=editor.select), cell(value_box)],
                tooltip=editor.help or None,
                hover=False,
            ),
            editor,
        )
        binder.watch(editor, "value", value_field.refresh)
        binder.watch(editor, "name", lambda: widget.set_name(f"env:{editor.name}"))
        binder.watch(editor, "is_selected", lambda: toggle_class(widget, "at-selected", editor.is_selected))
        return widget

    def _rebuild_tray_variables(self) -> None:
        fill(self._tray_rows, [_tray_variable_row(item) for item in self._model.tray_variable_rows])


def _tray_variable_row(item: TrayVariableRow) -> Gtk.Widget:
    name = label(item.name, "at-body", "at-secondary")
    value = label(item.value, "at-body", "at-tertiary", ellipsize=Pango.EllipsizeMode.MIDDLE)
    value.set_hexpand(True)
    tag = label(item.tag, "at-caption", "at-caution")
    help_text = label(item.help, "at-caption", wrap=True)
    widget = spaced(vbox(0, hbox(_TRAY_VARIABLE_SPACING, name, value, tag), help_text), TABLE_CELL_PADDING)
    widget.set_tooltip_text(item.help)
    return widget
