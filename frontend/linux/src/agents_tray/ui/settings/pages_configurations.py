"""The launch configurations page, like an IDE's run configurations (UI/Components/Settings/SettingsView.xaml,
Launch configurations).

The agent select, the table of its configurations ("without configuration" first; the radio drafts the one "New agent"
uses; a picker adds an empty one or a preset's copy, − removes, ⧉ copies), the agent's subscriptions each with the
configuration it starts with, then the selected configuration's editor: its name, its flags (a picker adds a known flag
or another one; − ↑ ↓), its environment variables (a picker adds a known or another one; −), the command line it adds
and its problems; last, what the tray itself sets in the agent's process, read-only. The flag and variable rows bind to
editors that live across refreshes, so typing never rebuilds a row; the rows are rebuilt when the view model replaces
the editors.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk, Pango

from agents_tray.design import icons
from agents_tray.domain.text import trim
from agents_tray.presentation.settings.row_editors import EnvRowEditor, FlagRowEditor
from agents_tray.presentation.settings.rows import (
    LaunchConfigRow,
    SubscriptionConfigRow,
    TelemetryRow,
    TrayVariableRow,
)
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton
from agents_tray.ui.settings.controls import Binder, Check, RadioGroup, Select, TextField, check_button, text_box
from agents_tray.ui.settings.layout import (
    ADD_PICKER_LIST_CHARS,
    ADD_PICKER_WIDTH,
    ARGUMENTS_COLUMN,
    EDITOR_MARGIN,
    FLAG_COLUMN,
    FORM_LABEL_SPACING,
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
    toggle_class,
    toolbar,
)
from agents_tray.ui.widgets import fill, hbox, label, vbox

_NAME_MAX_LENGTH = 40
_TRAY_VARIABLE_SPACING = 10
_SWITCH_VALUE = "—"


class ConfigurationsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._subscription_items: dict[str, SubscriptionConfigRow] = {}
        self._subscription_lines: tuple[_SubscriptionLine, ...] = ()
        self._flag_binder = binder.child()
        self._env_binder = binder.child()
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.launch_agent_options,
            lambda: model.selected_launch_agent,
            model.choose_launch_agent,
            name="configurations-agent",
            width=SELECT_WIDTH,
        )
        self._table_label = spaced(match_label("at-body"), TABLE_LABEL_MARGIN)
        self._new = Select(
            lambda: model.new_config_options,
            lambda: None,
            model.add_config_from,
            name="configurations-new",
            width=ADD_PICKER_WIDTH,
            list_chars=ADD_PICKER_LIST_CHARS,
        )
        self._remove = CardButton(
            ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_config, name="configurations-remove"
        )
        self._copy = CardButton(
            ButtonKind.ICON, icon=icons.COPY, on_click=model.copy_config, name="configurations-copy"
        )
        self._header = Header((SHOWN_COLUMN, None, ARGUMENTS_COLUMN))
        self._rows = vbox(0)
        self._rows.set_name("configurations-rows")
        self._help = match_caption(TABLE_HELP_MARGIN, "configurations-help")
        configurations = table(
            toolbar(self._new.widget, self._remove, self._copy),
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
            self._build_editor(),
            self._build_tray_variables(),
            self._build_telemetry(),
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("launch_agent_options", "selected_launch_agent"), self._agent.refresh)
        binder.watch(model, "new_config_options", self._new.refresh)
        binder.watch(model, "flag_options", self._add_flag.refresh)
        binder.watch(model, "env_options", self._add_variable.refresh)
        binder.watch(model, "config_rows", self._rebuild_configs)
        binder.watch(model, "subscription_config_rows", self._rebuild_subscriptions)
        binder.watch(model, "flag_rows", self._rebuild_flags)
        binder.watch(model, "env_rows", self._rebuild_variables)
        binder.watch(model, "tray_variable_rows", self._rebuild_tray_variables)
        binder.watch(model, "telemetry_rows", self._rebuild_telemetry)
        binder.watch(model, ("has_telemetry_rows", "has_telemetry_note", "telemetry_note"), self._show_telemetry)
        binder.watch(model, "config_name", self._name_field.refresh)
        binder.watch(
            model,
            (
                "has_config_editor",
                "has_flag_rows",
                "has_env_rows",
                "can_remove_config",
                "can_remove_flag",
                "can_remove_variable",
                "config_preview",
                "config_problems",
                "has_config_problems",
                "has_subscription_config_rows",
            ),
            self._show_state,
        )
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

    def _build_editor(self) -> Gtk.Widget:
        """The selected configuration: its name, flags and variables, the command line it adds, its problems."""
        model = self._model
        self._name_label = label("", "at-body")
        self._name_label.set_valign(Gtk.Align.CENTER)
        self._name = text_box("config-name", _NAME_MAX_LENGTH)
        self._name_field = TextField(self._name, lambda: model.config_name, self._put_name)
        self._arguments_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._add_flag = Select(
            lambda: model.flag_options,
            lambda: None,
            model.add_flag,
            width=ADD_PICKER_WIDTH,
            list_chars=ADD_PICKER_LIST_CHARS,
        )
        self._remove_flag = CardButton(ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_flag)
        self._flag_up = CardButton(ButtonKind.ICON, icon=icons.ARROW_UP, on_click=model.move_flag_up)
        self._flag_down = CardButton(ButtonKind.ICON, icon=icons.ARROW_DOWN, on_click=model.move_flag_down)
        self._flag_line = table_line()
        self._flag_rows = vbox(0)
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
        self._preview = caption(TABLE_HELP_MARGIN, name="config-preview")
        self._problems = caption(EDITOR_MARGIN, "at-critical", name="config-problems")
        flags = table(
            toolbar(self._add_flag.widget, self._remove_flag, self._flag_up, self._flag_down),
            self._flag_line,
            self._flag_rows,
        )
        variables = table(toolbar(self._add_variable.widget, self._remove_variable), self._env_line, self._env_rows)
        self._editor = vbox(
            0,
            spaced(hbox(FORM_LABEL_SPACING, self._name_label, self._name), SECTION_MARGIN),
            self._arguments_label,
            flags,
            self._environment_label,
            variables,
            self._preview,
            self._problems,
        )
        return self._editor

    def _build_tray_variables(self) -> Gtk.Widget:
        """What the tray itself sets in the agent's process: name, value, a "session only" tag and what it is for."""
        self._tray_label = spaced(label("", "at-body"), SECTION_MARGIN)
        self._tray_rows = vbox(0)
        self._tray_rows.set_name("configurations-tray-variables")
        self._tray_help = caption(TABLE_HELP_MARGIN)
        return vbox(0, self._tray_label, table(self._tray_rows), self._tray_help)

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
        self._new.set_placeholder(t.new_configuration)
        self._new.set_tooltip(t.add_configuration)
        self._remove.set_tooltip_text(t.remove_configuration)
        self._copy.set_tooltip_text(t.copy_configuration)
        self._header.set_texts(t.column_default, t.column_name, t.column_arguments)
        self._help.set_label(t.configurations_help)
        self._subscriptions_label.set_label(t.subscriptions_field)
        self._subscriptions_help.set_label(t.subscriptions_config_help)
        self._name_label.set_label(t.config_name_field)
        self._arguments_label.set_label(t.arguments_field)
        self._add_flag.set_placeholder(t.add_flag)
        self._remove_flag.set_tooltip_text(t.remove_row)
        self._flag_up.set_tooltip_text(t.move_up)
        self._flag_down.set_tooltip_text(t.move_down)
        self._environment_label.set_label(t.environment_field)
        self._add_variable.set_placeholder(t.add_variable)
        self._remove_variable.set_tooltip_text(t.remove_row)
        self._tray_label.set_label(t.tray_variables_field)
        self._tray_help.set_label(t.tray_variables_help)

    def _show_state(self) -> None:
        model = self._model
        self._remove.set_sensitive(model.can_remove_config)
        self._copy.set_sensitive(model.can_remove_config)
        self._subscriptions.set_visible(model.has_subscription_config_rows)
        self._editor.set_visible(model.has_config_editor)
        self._flag_line.set_visible(model.has_flag_rows)
        for button in (self._remove_flag, self._flag_up, self._flag_down):
            button.set_sensitive(model.can_remove_flag)
        self._env_line.set_visible(model.has_env_rows)
        self._remove_variable.set_sensitive(model.can_remove_variable)
        self._preview.set_label(model.config_preview)
        self._problems.set_label(model.config_problems)
        self._problems.set_visible(model.has_config_problems)

    def _marks(self) -> None:
        on = self._model.highlight.configurations
        set_match(self._table_label, on)
        set_match(self._help, on)

    def _put_name(self, text: str) -> None:
        self._model.config_name = text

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

        widget = row(
            [
                cell(radio, SHOWN_COLUMN),
                cell(name, None, "name", select),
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

    # The selected configuration's flags and variables.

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

    # What the tray sets itself.

    def _rebuild_tray_variables(self) -> None:
        fill(self._tray_rows, [_tray_variable_row(item) for item in self._model.tray_variable_rows])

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


def _tray_variable_row(item: TrayVariableRow) -> Gtk.Widget:
    name = label(item.name, "at-body", "at-secondary")
    value = label(item.value, "at-body", "at-tertiary", ellipsize=Pango.EllipsizeMode.MIDDLE)
    value.set_hexpand(True)
    tag = label(item.tag, "at-caption", "at-caution")
    help_text = label(item.help, "at-caption", wrap=True)
    widget = spaced(vbox(0, hbox(_TRAY_VARIABLE_SPACING, name, value, tag), help_text), TABLE_CELL_PADDING)
    widget.set_tooltip_text(item.help)
    return widget
