"""Settings › Launch › Method (UI/Components/Settings/SettingsView.xaml, the Method page).

Laid out like Configurations: the subscription select ("All subscriptions" first: the default method), then the table
of the apps agents start in with the picked one's method checked ("Default (…)" first for a subscription: it follows
the default). A row is its radio, the app's icon and name (a "system" tag on the system's terminal), its version, and
in the plugin column the plugin's state, a dash for a terminal or "Install Plugin"; every row is as high as one with
the button, so they line up. Under the table what it sets, what the last installs said, and the red line while a chosen
IDE lacks the plugin (OK / Apply wait: the view model's can_save). What Stop closes stands above it all: the table grows
with the apps found, and under it the choice would leave the window.
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.rows import LaunchMethodRow
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.app_icon import AppIcon
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.settings.controls import Binder, Check, RadioGroup, Select, check_button
from agents_toolkit.ui.settings.layout import (
    METHOD_ICON_SIZE,
    PLUGIN_COLUMN,
    SELECT_WIDTH,
    SHOWN_COLUMN,
    TABLE_ACTION_ROW_HEIGHT,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    VERSION_COLUMN,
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
)
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_NAME_SPACING = 8
_RESTART_SPACING = 6
_NO_PLUGIN = "—"


class MethodPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._items: dict[str, LaunchMethodRow] = {}
        self._stop_label = label("", "at-body")
        self._stop = Select(
            lambda: model.stop_options,
            lambda: model.selected_stop,
            model.choose_stop_action,
            name="stop-action",
            width=SELECT_WIDTH,
        )
        self._scope_field = label("", "at-body")
        self._scope = Select(
            lambda: model.method_scope_options,
            lambda: model.selected_method_scope,
            model.choose_method_scope,
            name="method-scope",
            width=SELECT_WIDTH,
        )
        self._table_label = spaced(match_label("at-body"), TABLE_LABEL_MARGIN)
        self._header = Header((SHOWN_COLUMN, None, VERSION_COLUMN, PLUGIN_COLUMN))
        self._searching = spaced(label("", "at-body", "at-tertiary", wrap=True), TABLE_CELL_PADDING)
        self._rows = vbox(0)
        self._rows.set_name("method-apps")
        self._help = match_caption(TABLE_HELP_MARGIN, "method-help")
        self._notes = caption(TABLE_HELP_MARGIN, name="plugin-note")
        self._blocked = caption(TABLE_HELP_MARGIN, "at-critical", name="method-blocked")
        for child in (
            field_row(self._stop_label, self._stop.widget),
            field_row(self._scope_field, self._scope.widget),
            self._table_label,
            table(self._header.widget, table_line(), self._searching, self._rows),
            self._help,
            self._notes,
            self._blocked,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("t", "method_choice_column"), self._header_texts)
        binder.watch(model, ("stop_options", "selected_stop"), self._stop.refresh)
        binder.watch(model, ("method_scope_options", "selected_method_scope"), self._scope.refresh)
        binder.watch(model, "method_rows", self._rebuild_rows)
        binder.watch(
            model,
            (
                "is_searching_apps",
                "method_table_help",
                "method_notes",
                "has_method_notes",
                "is_method_blocked",
                "method_blocked_text",
            ),
            self._show_state,
        )
        binder.watch(model, "highlight", self._marks)

    def _texts(self) -> None:
        t = self._model.t
        self._scope_field.set_label(t.method_scope_field)
        self._table_label.set_label(t.methods_field)
        self._searching.set_label(t.method_searching)
        self._stop_label.set_label(t.stop_action_field)
        self._stop.widget.set_tooltip_text(t.stop_action_help)

    def _header_texts(self) -> None:
        t = self._model.t
        self._header.set_texts(self._model.method_choice_column, t.column_name, t.column_version, t.column_plugin)

    def _show_state(self) -> None:
        model = self._model
        self._searching.set_visible(model.is_searching_apps)
        self._help.set_label(model.method_table_help)
        self._notes.set_label(model.method_notes)
        self._notes.set_visible(model.has_method_notes)
        self._blocked.set_label(model.method_blocked_text)
        self._blocked.set_visible(model.is_method_blocked)

    def _marks(self) -> None:
        on = self._model.highlight.methods
        for widget in (self._table_label, self._help):
            set_match(widget, on)

    def _rebuild_rows(self) -> None:
        rows = self._model.method_rows
        self._items = {item.id: item for item in rows}
        group = RadioGroup()
        fill(self._rows, [self._method_row(item, group) for item in rows])

    def _method_row(self, item: LaunchMethodRow, group: RadioGroup) -> Gtk.Widget:
        """A method: the radio, the name and the version choose it; the plugin cell has its own button."""
        model = self._model
        row_id = item.id

        def choose() -> None:
            model.choose_method(row_id)

        def is_checked() -> bool:
            current = self._items.get(row_id)
            return current is not None and current.is_default

        radio = check_button("choose")
        Check(radio, is_checked, choose, group)
        version = cell_label("at-secondary")
        version.set_label(item.version)
        widget = row(
            [
                cell(radio, SHOWN_COLUMN),
                cell(_name(item), None, "name", choose),
                cell(version, VERSION_COLUMN, "version", choose),
                cell(self._plugin(item), PLUGIN_COLUMN),
            ],
            name=f"method:{row_id}",
            tooltip=item.detail or None,
        )
        widget.set_size_request(-1, TABLE_ACTION_ROW_HEIGHT)
        return tag_model(widget, item)

    def _plugin(self, item: LaunchMethodRow) -> Gtk.Widget:
        """The plugin's state, "Install Plugin" (or "Update Plugin") while the IDE lacks the current one, or a dash."""
        if item.show_install:
            app_id = item.id
            install = CardButton(
                ButtonKind.STANDARD,
                item.install_text,
                on_click=lambda: self._model.install_helper(app_id),
                name="install-plugin",
            )
            install.set_halign(Gtk.Align.START)
            install.set_sensitive(item.can_install)
            return install
        if item.show_restart:
            return _restart(item)
        if item.has_helper_text:
            state = cell_label("at-secondary")
            state.set_label(item.helper_text)
            state.set_name("plugin-state")
            return state
        dash = cell_label("at-tertiary")
        dash.set_label(_NO_PLUGIN)
        return dash


def _restart(item: LaunchMethodRow) -> Gtk.Widget:
    """The IDE runs without the plugin just installed: a yellow warning sign and "Restart needed", the tooltip says what
    to restart."""
    sign = Glyph(icons.WARNING)
    sign.add_css_class("at-caution")
    text = cell_label("at-secondary")
    text.set_label(item.restart_text)
    text.set_hexpand(True)  # the rest of the cell (a cell label asks for no width of its own)
    line = hbox(_RESTART_SPACING, sign, text)
    line.set_tooltip_text(item.restart_tip)
    line.set_name("plugin-restart")
    return line


def _name(item: LaunchMethodRow) -> Gtk.Widget:
    """The app's icon, its name (secondary for "Default (…)" and an app that is gone) and its tag ("system")."""
    icon = AppIcon(METHOD_ICON_SIZE)
    icon.show_app(item.app)
    icon.set_valign(Gtk.Align.CENTER)
    name = label(item.name, "at-body", *(("at-secondary",) if item.is_none else ()))
    parts: list[Gtk.Widget] = [icon, name]
    if item.has_tag:
        parts.append(label(item.tag, "at-caption", "at-tertiary"))
    line = hbox(_NAME_SPACING, *parts)
    line.set_halign(Gtk.Align.START)
    return line
