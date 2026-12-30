"""The agent versions page, "Installations" (UI/Components/Settings/SettingsView.xaml, Agent versions).

The agent select, a table of its installs found by the scan (the radio drafts the one the tray runs, PATH marks what a
terminal runs, a tap selects the row a switch or an uninstall acts on) with Install… (an agent without installs),
Switch version… and Uninstall… over it, each a sheet (versions_sheet.py); then the freeze (drafted), what it writes,
who else updates the install, and a frozen agent that moved on.
"""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.presentation.settings.rows import InstallRow
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Binder, Check, RadioGroup, Select, check_button
from agents_toolkit.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_BUTTON_SPACING,
    FORM_BUTTONS_MARGIN,
    METHOD_COLUMN,
    SELECT_WIDTH,
    SHOWN_COLUMN,
    TABLE_HELP_MARGIN,
    VERSION_COLUMN,
    Header,
    caption,
    cell,
    cell_label,
    empty_note,
    field_row,
    match_caption,
    match_label,
    row,
    section_title,
    set_match,
    spaced,
    table,
    table_line,
    toolbar,
)
from agents_toolkit.ui.settings.machine_select import MachineSelect
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_PATH_MARK_SPACING = 6


class VersionsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._machine = MachineSelect(
            "versions",
            lambda: model.machine_options,
            lambda: model.selected_version_machine,
            model.choose_version_machine,
        )
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.version_agent_options,
            lambda: model.selected_version_agent,
            model.choose_version_agent,
            name="versions-agent",
            width=SELECT_WIDTH,
        )
        # The label and "scan again" on one line: the page has to fit the window without scrolling.
        self._installs_label = match_label("at-body", name="versions-installs-field")
        self._installs_label.set_valign(Gtk.Align.CENTER)
        self._installs_label.set_hexpand(True)
        self._rescan = CardButton(ButtonKind.ICON, icon=icons.REFRESH, on_click=model.rescan, name="versions-rescan")
        self._header = Header((SHOWN_COLUMN, METHOD_COLUMN, VERSION_COLUMN, None))
        self._header_line = table_line()
        self._rows = vbox(0)
        self._rows.set_name("versions-installs")
        self._not_installed = empty_note("versions-not-installed")
        self._installs_help = match_caption(TABLE_HELP_MARGIN, "versions-installs-help")
        self._install = CardButton(ButtonKind.TEXT, on_click=model.open_install, name="versions-install")
        self._switch = CardButton(ButtonKind.TEXT, on_click=model.open_switch, name="versions-switch")
        self._uninstall = CardButton(ButtonKind.TEXT, on_click=model.open_uninstall, name="versions-uninstall")
        self.append(self._machine.widget)
        self.append(field_row(self._agent_field, self._agent.widget))
        self.append(hbox(0, self._installs_label, self._rescan))
        self.append(
            table(
                toolbar(self._install, self._switch, self._uninstall),
                table_line(),
                self._header.widget,
                self._header_line,
                self._rows,
                self._not_installed,
            )
        )
        self.append(self._installs_help)
        self.append(self._build_updates())
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("machine_options", "selected_version_machine"), self._machine.refresh)
        binder.watch(
            model,
            ("has_servers", "versions_machine_note", "has_versions_machine_note"),
            lambda: self._machine.show(model.has_servers, model.versions_machine_note),
        )
        binder.watch(model, "installs_field_text", lambda: self._installs_label.set_label(model.installs_field_text))
        binder.watch(model, ("version_agent_options", "selected_version_agent"), self._agent.refresh)
        binder.watch(model, "install_rows", self._rebuild)
        binder.watch(model, ("versions_view", "has_no_install_rows"), self._show_view)
        binder.watch(model, ("can_open_install", "can_open_install_actions"), self._show_actions)
        binder.watch(model, "highlight", self._marks)

    def _build_updates(self) -> Gtk.Widget:
        """The freeze (drafted), what it writes, who else updates the install, a frozen agent that moved on."""
        model = self._model
        self._updates_title = section_title("versions-updates-title")
        self._freeze = check_button("versions-freeze")
        self._freeze_check = Check(self._freeze, lambda: model.versions_view.freeze_checked, model.toggle_freeze)
        self._freeze_help = caption(EDITOR_MARGIN, name="versions-freeze-help")
        self._updates_note = caption(EDITOR_MARGIN, name="versions-updates-note")
        self._drift_text = caption((0, 0, 0, 0), "at-caution", name="versions-drift-text")
        self._switch_back = CardButton(ButtonKind.STANDARD, on_click=model.switch_back, name="versions-switch-back")
        self._keep = CardButton(ButtonKind.TEXT, on_click=model.keep_version, name="versions-keep")
        drift_buttons = spaced(hbox(FORM_BUTTON_SPACING, self._switch_back, self._keep), FORM_BUTTONS_MARGIN)
        self._drift = spaced(vbox(0, self._drift_text, drift_buttons), EDITOR_MARGIN)
        self._drift.set_name("versions-drift")
        return vbox(0, self._updates_title, self._freeze, self._freeze_help, self._updates_note, self._drift)

    def _texts(self) -> None:
        t = self._model.t
        self._machine.set_texts(t.machine_select_field)
        self._agent_field.set_label(t.agent_field)
        self._installs_label.set_label(self._model.installs_field_text)
        self._rescan.set_tooltip_text(t.rescan_tip)
        self._header.set_texts(t.column_tray, t.column_method, t.column_version, t.column_path)
        self._not_installed.set_label(t.agent_not_installed)
        self._installs_help.set_label(t.installs_help)
        self._install.set_text(t.install_button)
        self._switch.set_text(t.switch_version_button)
        self._uninstall.set_text(t.uninstall_button)
        self._updates_title.set_label(t.updates_title)
        self._freeze.set_label(t.freeze_updates)

    def _show_view(self) -> None:
        view = self._model.versions_view
        installed = view.has_installs
        self._header.widget.set_visible(installed)
        self._header_line.set_visible(installed)
        self._not_installed.set_visible(self._model.has_no_install_rows)
        self._freeze_check.refresh()
        self._freeze.set_sensitive(view.can_freeze)
        self._freeze_help.set_label(view.freeze_help)
        self._freeze_help.set_tooltip_text(view.freeze_places or None)
        self._updates_note.set_label(view.updates_note)
        self._updates_note.set_visible(view.has_updates_note)
        self._drift.set_visible(view.has_drift)
        self._drift_text.set_label(view.drift_text)
        self._switch_back.set_text(view.switch_back_text)
        self._switch_back.set_sensitive(view.can_switch_back)
        self._keep.set_text(view.keep_text)

    def _show_actions(self) -> None:
        self._install.set_sensitive(self._model.can_open_install)
        self._switch.set_sensitive(self._model.can_open_install_actions)
        self._uninstall.set_sensitive(self._model.can_open_install_actions)

    def _marks(self) -> None:
        highlight = self._model.highlight
        set_match(self._installs_label, highlight.installs)
        set_match(self._installs_help, highlight.installs)
        set_match(self._updates_title, highlight.freeze)

    def _rebuild(self) -> None:
        group = RadioGroup()
        fill(self._rows, [self._row(item, group) for item in self._model.install_rows])

    def _row(self, item: InstallRow, group: RadioGroup) -> Gtk.Widget:
        model = self._model
        executable = item.executable
        radio = check_button("tray")
        Check(radio, lambda: item.is_tray, lambda: model.choose_install(executable), group)
        method = cell_label()
        method.set_label(item.method)
        version = cell_label()
        version.set_label(item.version)
        path = cell_label("at-secondary", ellipsize=Pango.EllipsizeMode.MIDDLE)
        path.set_label(executable)
        path.set_hexpand(True)
        path_line = hbox(_PATH_MARK_SPACING, path)
        if item.is_on_path:
            path_line.append(label(item.on_path_text, "at-caption", "at-accent-text"))

        def select() -> None:
            model.select_install(executable)

        widget = row(
            [
                cell(radio, SHOWN_COLUMN),
                cell(method, METHOD_COLUMN, "method", select),
                cell(version, VERSION_COLUMN, "version", select),
                cell(path_line, None, "path", select),
            ],
            selected=item.is_selected,
            name=f"install:{executable}",
            tooltip=executable,
        )
        return tag_model(widget, item)
