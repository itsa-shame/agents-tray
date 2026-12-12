"""The agent versions page, "Installations" (UI/Components/Settings/SettingsView.xaml, Agent versions).

The agent select, a table of its installs found by the scan (the radio drafts the one the tray runs, PATH marks what a
terminal runs, a tap selects the row a switch or an uninstall acts on), under it what removing the selected install
does with "Uninstall…"; for an agent without installs the install method select with "Install…"; the version select
with "Switch…" (a terminal), the feed's state and what a switch runs; then the freeze (drafted), what it writes, who
else updates the install, and a frozen agent that moved on.
"""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_tray.design import icons
from agents_tray.presentation.settings.rows import InstallRow
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton
from agents_tray.ui.settings.controls import Binder, Check, RadioGroup, Select, check_button
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_BUTTON_SPACING,
    FORM_BUTTONS_MARGIN,
    FORM_LABEL_SPACING,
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
    form_button,
    match_caption,
    match_label,
    row,
    section_title,
    set_match,
    spaced,
    table,
    table_line,
    toggle_class,
)
from agents_tray.ui.settings.machine_select import MachineSelect
from agents_tray.ui.widgets import fill, hbox, label, vbox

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
        self.append(self._machine.widget)
        self.append(field_row(self._agent_field, self._agent.widget))
        self.append(hbox(0, self._installs_label, self._rescan))
        self.append(table(self._header.widget, self._header_line, self._rows, self._not_installed))
        self.append(self._installs_help)
        self.append(self._build_uninstall())
        self.append(self._build_install())
        self.append(self._build_switch())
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
        binder.watch(model, ("install_method_options", "selected_install_method"), self._method.refresh)
        binder.watch(model, ("target_version_options", "selected_target_version"), self._target.refresh)
        binder.watch(model, "install_rows", self._rebuild)
        binder.watch(model, ("versions_view", "has_no_install_rows"), self._show_view)
        binder.watch(model, "highlight", self._marks)

    def _build_uninstall(self) -> Gtk.Widget:
        """The selected install: what removing it runs or removes (or why it cannot), and "Uninstall…"."""
        self._uninstall_help = label("", "at-caption", wrap=True, name="versions-uninstall-help")
        self._uninstall_help.set_hexpand(True)
        self._uninstall_help.set_valign(Gtk.Align.CENTER)
        self._uninstall = form_button(ButtonKind.STANDARD, self._model.uninstall_agent, "versions-uninstall")
        self._uninstall.set_valign(Gtk.Align.CENTER)
        self._uninstall_line = spaced(hbox(FORM_LABEL_SPACING, self._uninstall_help, self._uninstall), EDITOR_MARGIN)
        return self._uninstall_line

    def _build_install(self) -> Gtk.Widget:
        """Not installed: the methods to install the agent with, and the command the picked one runs in a terminal."""
        model = self._model
        self._install_title = section_title()
        self._install_field = label("", "at-body")
        self._method = Select(
            lambda: model.install_method_options,
            lambda: model.selected_install_method,
            model.choose_install_method,
            name="versions-install-method",
            width=SELECT_WIDTH,
        )
        self._install = form_button(ButtonKind.ACCENT, model.install_agent, "versions-install")
        line = field_row(self._install_field, self._method.widget)
        line.set_margin_top(0)
        line.append(self._install)
        self._install_help = caption(EDITOR_MARGIN, name="versions-install-help")
        self._install_block = vbox(0, self._install_title, line, self._install_help)
        return self._install_block

    def _build_switch(self) -> Gtk.Widget:
        """Installed: the version the selected install moves to, the feed's state, what a switch runs."""
        model = self._model
        self._version_title = section_title()
        self._switch_field = label("", "at-body")
        self._target = Select(
            lambda: model.target_version_options,
            lambda: model.selected_target_version,
            model.choose_target_version,
            name="versions-target",
            width=SELECT_WIDTH,
        )
        self._switch = form_button(ButtonKind.ACCENT, model.switch_version, "versions-switch")
        line = field_row(self._switch_field, self._target.widget)
        line.set_margin_top(0)
        line.append(self._switch)
        self._feed_status = caption(TABLE_HELP_MARGIN, name="versions-feed-status")
        self._switch_help = caption(EDITOR_MARGIN, name="versions-switch-help")
        self._still_updating = caption(EDITOR_MARGIN, "at-caution", name="versions-still-updating")
        self._switch_block = vbox(
            0, self._version_title, line, self._feed_status, self._switch_help, self._still_updating
        )
        return self._switch_block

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
        self._uninstall.set_text(t.uninstall_button)
        self._install_title.set_label(t.install_title)
        self._install_field.set_label(t.install_field)
        self._install.set_text(t.install_button)
        self._version_title.set_label(t.version_title)
        self._switch_field.set_label(t.switch_field)
        self._switch.set_text(t.switch_button)
        self._still_updating.set_label(t.switch_still_updating)
        self._updates_title.set_label(t.updates_title)
        self._freeze.set_label(t.freeze_updates)

    def _show_view(self) -> None:
        view = self._model.versions_view
        installed = view.has_installs
        self._header.widget.set_visible(installed)
        self._header_line.set_visible(installed)
        self._not_installed.set_visible(self._model.has_no_install_rows)
        self._uninstall_line.set_visible(installed)
        self._uninstall_help.set_label(view.uninstall_help)
        self._uninstall.set_sensitive(view.can_uninstall)
        self._install_block.set_visible(self._model.has_no_install_rows)
        self._install.set_sensitive(view.can_install)
        self._install_help.set_label(view.install_help)
        self._install_help.set_visible(view.has_install_help)
        self._switch_block.set_visible(installed)
        self._switch.set_sensitive(view.can_switch)
        self._feed_status.set_label(view.feed_status)
        self._feed_status.set_visible(view.has_feed_status)
        toggle_class(self._feed_status, "at-critical", view.is_feed_error)
        self._switch_help.set_label(view.switch_help)
        self._switch_help.set_visible(view.has_switch_help)
        self._still_updating.set_visible(view.show_still_updating)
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
