"""An Installations sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/Sheets/VersionsSheet.xaml): the first step picks what runs (an install's method, a switch's
version with the feed's state, or what removing the install does) with the command it runs; the second says what the
scan found once it shows the result. The picks are the settings' own. The frame (sheet_frame.py) has the title, the
path, the wait and the buttons."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.settings.sheets.versions_sheet import VersionsSheet
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.ui.settings.controls import Binder, Select
from agents_toolkit.ui.settings.layout import (
    EDITOR_MARGIN,
    SELECT_WIDTH,
    TABLE_HELP_MARGIN,
    caption,
    field_row,
    toggle_class,
)
from agents_toolkit.ui.widgets import label, vbox


class VersionsSheetView:
    def __init__(self, sheet: VersionsSheet, model: SettingsViewModel, binder: Binder) -> None:
        self._sheet = sheet
        self._model = model
        t = model.t
        self._subject = label(sheet.subject, "at-body", wrap=True, name="versions-sheet-subject")
        self._subject.set_visible(sheet.has_subject)
        self._method = Select(
            lambda: model.install_method_options,
            lambda: model.selected_install_method,
            model.choose_install_method,
            name="versions-install-method",
            width=SELECT_WIDTH,
        )
        self._install_help = caption(EDITOR_MARGIN, name="versions-install-help")
        self._install = vbox(0, field_row(label(t.install_field, "at-body"), self._method.widget), self._install_help)
        self._target = Select(
            lambda: model.target_version_options,
            lambda: model.selected_target_version,
            model.choose_target_version,
            name="versions-target",
            width=SELECT_WIDTH,
        )
        self._feed_status = caption(TABLE_HELP_MARGIN, name="versions-feed-status")
        self._switch_help = caption(EDITOR_MARGIN, name="versions-switch-help")
        self._still_updating = caption(EDITOR_MARGIN, "at-caution", name="versions-still-updating")
        self._still_updating.set_label(t.switch_still_updating)
        self._switch = vbox(
            0,
            field_row(label(t.switch_field, "at-body"), self._target.widget),
            self._feed_status,
            self._switch_help,
            self._still_updating,
        )
        self._uninstall_help = caption(EDITOR_MARGIN, name="versions-uninstall-help")
        self._choice = vbox(0, self._subject, self._install, self._switch, self._uninstall_help)
        self._done = caption(EDITOR_MARGIN, "at-accent-text", name="versions-sheet-done")
        content = vbox(0, self._choice, self._done)
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        self._install.set_visible(sheet.is_install)
        self._switch.set_visible(sheet.is_switch)
        binder.watch(model, ("install_method_options", "selected_install_method"), self._method.refresh)
        binder.watch(model, ("target_version_options", "selected_target_version"), self._target.refresh)
        binder.watch(model, "versions_view", self._show_view)
        binder.watch(sheet, ("is_choice_step", "done_text", "has_done"), self._show_step)

    def _show_view(self) -> None:
        view = self._model.versions_view
        self._install_help.set_label(view.install_help)
        self._install_help.set_visible(view.has_install_help)
        self._feed_status.set_label(view.feed_status)
        self._feed_status.set_visible(view.has_feed_status)
        toggle_class(self._feed_status, "at-critical", view.is_feed_error)
        self._switch_help.set_label(view.switch_help)
        self._switch_help.set_visible(view.has_switch_help)
        self._still_updating.set_visible(view.show_still_updating)
        self._uninstall_help.set_label(view.uninstall_help)
        self._uninstall_help.set_visible(self._sheet.is_uninstall and view.has_uninstall_help)

    def _show_step(self) -> None:
        sheet = self._sheet
        self._choice.set_visible(sheet.is_choice_step)
        self._done.set_label(sheet.done_text or "")
        self._done.set_visible(sheet.has_done)
