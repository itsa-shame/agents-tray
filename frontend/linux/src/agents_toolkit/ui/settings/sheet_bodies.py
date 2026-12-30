"""The step's page of each sheet over the settings window (docs/settings-sheets/PLAN.md), and the two small ones: a
subscription's (its name; for one of this computer its browser profile and its switch of the common memory) and a
server's update (why, then the run's steps and what it did)."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.folders.patterns_sheet import PatternsSheet
from agents_toolkit.presentation.machines.update_sheet import UpdateSheet
from agents_toolkit.presentation.memory.import_sheet import MemoryImportSheet
from agents_toolkit.presentation.settings.sheets.configuration_sheet import ConfigurationSheet
from agents_toolkit.presentation.settings.sheets.subscription_sheet import SubscriptionSheet
from agents_toolkit.presentation.settings.sheets.sync_sheet import SyncSheet
from agents_toolkit.presentation.settings.sheets.token_sheet import TokenSheet
from agents_toolkit.presentation.settings.sheets.versions_sheet import VersionsSheet
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.toolkit.clear_sheet import ToolkitClearSheet
from agents_toolkit.presentation.toolkit.history_sheet import ToolkitHistorySheet
from agents_toolkit.presentation.toolkit.merge_sheet import ToolkitMergeSheet
from agents_toolkit.ui.folders.patterns_sheet import PatternsSheetView
from agents_toolkit.ui.machines.run_steps import RunStepsView
from agents_toolkit.ui.settings.browser_section import BrowserSection
from agents_toolkit.ui.settings.configuration_sheet import ConfigurationSheetView
from agents_toolkit.ui.settings.controls import Binder, Check, TextField, check_button, on_activate, text_box
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, FIELD_LABEL_MARGIN, TABLE_HELP_MARGIN, caption, spaced
from agents_toolkit.ui.settings.memory_import_sheet import MemoryImportSheetView
from agents_toolkit.ui.settings.sync_form import SyncSheetView
from agents_toolkit.ui.settings.token_sheet import TokenSheetView
from agents_toolkit.ui.settings.toolkit_history_sheet import ToolkitClearSheetView, ToolkitHistorySheetView
from agents_toolkit.ui.settings.toolkit_sheet import ToolkitSheetView
from agents_toolkit.ui.settings.versions_sheet import VersionsSheetView
from agents_toolkit.ui.widgets import label, vbox

_NAME_MAX_LENGTH = 32


def body_for(sheet: SheetViewModel, model: SettingsViewModel, binder: Binder) -> Gtk.Widget:
    """The sheet's page, bound with `binder` (released when the sheet closes)."""
    if isinstance(sheet, SubscriptionSheet):
        return SubscriptionSheetView(sheet, model, binder).widget
    if isinstance(sheet, SyncSheet):
        return SyncSheetView(sheet, binder).widget
    if isinstance(sheet, ConfigurationSheet):
        return ConfigurationSheetView(sheet, model, binder).widget
    if isinstance(sheet, VersionsSheet):
        return VersionsSheetView(sheet, model, binder).widget
    if isinstance(sheet, TokenSheet):
        return TokenSheetView(sheet, binder).widget
    if isinstance(sheet, MemoryImportSheet):
        return MemoryImportSheetView(sheet, binder).widget
    if isinstance(sheet, ToolkitMergeSheet):
        return ToolkitSheetView(sheet, binder).widget
    if isinstance(sheet, ToolkitHistorySheet):
        return ToolkitHistorySheetView(sheet, binder).widget
    if isinstance(sheet, ToolkitClearSheet):
        return ToolkitClearSheetView(sheet, binder).widget
    if isinstance(sheet, UpdateSheet):
        return UpdateSheetView(sheet, binder).widget
    if isinstance(sheet, PatternsSheet):
        return PatternsSheetView(sheet, binder).widget
    return Gtk.Box()


class SubscriptionSheetView:
    """A subscription's sheet (SubscriptionSheet; the Windows client's SubscriptionSheet.xaml): its name; for one of
    this computer its browser profile (the settings' own select, Open browser and New profile, drafted like the page
    was) and its switch of the common memory with what it does; the refusal of a rename or of the switch. Enter in the
    name saves."""

    def __init__(self, sheet: SubscriptionSheet, model: SettingsViewModel, binder: Binder) -> None:
        self._sheet = sheet
        self._model = model
        t = model.t
        name_label = spaced(label(t.add_name, "at-body"), FIELD_LABEL_MARGIN)
        self._name = text_box("subscription-name", _NAME_MAX_LENGTH)
        self._name.set_sensitive(sheet.can_rename)
        self._name_field = TextField(self._name, lambda: sheet.name, self._put_name)
        on_activate(self._name, sheet.primary)
        self._browser = BrowserSection(
            "subscriptions",
            lambda: model.browser_options,
            lambda: model.selected_browser_option,
            model.choose_browser_profile,
            model.open_browser,
            model.new_browser_profile,
            open_name="subscriptions-open-browser",
        )
        self._browser.set_texts(t)
        self._browser.widget.set_name("subscriptions-browser")
        self._memory = check_button("subscriptions-memory-connect", t.memory_connect)
        self._memory_check = Check(self._memory, lambda: sheet.connect_memory, sheet.toggle_memory)
        self._memory_help = caption(TABLE_HELP_MARGIN, name="subscriptions-memory-help")
        memory = spaced(vbox(0, self._memory, self._memory_help), EDITOR_MARGIN)
        memory.set_name("subscriptions-memory")
        self._error = caption(EDITOR_MARGIN, "at-critical", name="subscription-error")
        content = vbox(0, name_label, self._name, self._browser.widget, memory, self._error)
        self._browser.widget.set_visible(sheet.is_local)
        memory.set_visible(sheet.is_local)
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        binder.watch(sheet, "name", self._name_field.refresh)
        binder.watch(sheet, ("connect_memory", "memory_help"), self._show_memory)
        binder.watch(sheet, ("error", "has_error"), self._show_error)
        binder.watch(model, "browser_options", self._browser.refresh_options)
        binder.watch(
            model,
            (
                "selected_browser_option",
                "browser_help",
                "has_no_browsers",
                "can_open_browser",
                "can_create_browser_profile",
            ),
            self._show_browser,
        )

    def _put_name(self, text: str) -> None:
        self._sheet.name = text

    def _show_memory(self) -> None:
        self._memory_check.refresh()
        self._memory_help.set_label(self._sheet.memory_help)

    def _show_error(self) -> None:
        self._error.set_label(self._sheet.error or "")
        self._error.set_visible(self._sheet.has_error)

    def _show_browser(self) -> None:
        model = self._model
        self._browser.refresh_options()
        self._browser.set_help(model.browser_help)
        self._browser.set_state(
            no_browsers=model.has_no_browsers,
            can_create=model.can_create_browser_profile,
            can_open=model.can_open_browser,
        )


class UpdateSheetView:
    """A server's update in its sheet (UpdateSheet; the Windows client's UpdateSheet.xaml): what Update does, why the
    server needs it, then the run's steps and what it did. The run is the Machines page's own, so the sheet shows it
    again when it opens during or after one."""

    def __init__(self, sheet: UpdateSheet, binder: Binder) -> None:
        self._sheet = sheet
        machines = sheet.machines
        t = machines.t
        help_text = caption(EDITOR_MARGIN)
        help_text.set_label(t.update_sheet_help)
        self._reason = caption(EDITOR_MARGIN, "at-caution", name="update-sheet-reason")
        self._steps = RunStepsView(binder, machines.update_run)
        self._done = caption((0, 4, 0, 0), "at-success", name="machine-update-done")
        self._run = vbox(0, self._steps, self._done)
        content = vbox(0, help_text, self._reason, self._run)
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        binder.watch(machines, ("update_help", "has_update_help"), self._show_reason)
        binder.watch(machines, ("shows_update", "update_done_text", "has_update_done"), self._show_run)

    def _show_reason(self) -> None:
        machines = self._sheet.machines
        self._reason.set_label(machines.update_help)
        self._reason.set_visible(machines.has_update_help)

    def _show_run(self) -> None:
        machines = self._sheet.machines
        self._run.set_visible(machines.shows_update)
        self._done.set_label(machines.update_done_text)
        self._done.set_visible(machines.has_update_done)
