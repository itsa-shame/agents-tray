"""The copy to another agent in its sheet, and what a new subscription's form has besides the master's items
(docs/shared-memory/PLAN.md, T1 to T7; the Windows client's TransferSheet.xaml and the Add subscription window's
sources).

The copy's sheet: the target select with the help, the kinds to tick, the changes they make one to a line with what
the target agent will not honour of each, then what it did. A new subscription's extras: the machine's subscriptions as
sources with what the ticked ones would copy, and Connect to common memory.
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_tray.presentation.settings.editors import AddFolderEditor, SourceChoice
from agents_tray.presentation.settings.sheets.transfer_sheet import TransferSheet, TransferStep
from agents_tray.presentation.settings.transfer_editor import TransferKindChoice
from agents_tray.presentation.texts import Texts
from agents_tray.ui.automation import tag_model
from agents_tray.ui.machines.form import mono
from agents_tray.ui.machines.style import install_styles
from agents_tray.ui.settings.controls import Binder, Check, Select, check_button
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FIELD_LABEL_MARGIN,
    SELECT_WIDTH,
    caption,
    field_row,
    spaced,
)
from agents_tray.ui.widgets import fill, label, vbox


class TransferSheetView:
    """The copy's sheet (docs/settings-sheets/PLAN.md; the Windows client's Settings/Sheets/TransferSheet.xaml): Target
    picks the subscription written to with the help, Choose the kinds, Review and Done what they change and then what
    the copy did. The frame (sheet_frame.py) has the title, the path and the buttons."""

    def __init__(self, sheet: TransferSheet, binder: Binder) -> None:
        self._sheet = sheet
        editor = sheet.transfer
        self._kind_binder = binder.child()
        self._target_label = label("", "at-body")
        self._target = Select(
            lambda: editor.targets,
            lambda: editor.selected_target,
            editor.choose_target,
            name="transfer-form-target",
            width=SELECT_WIDTH,
        )
        self._help = caption(EDITOR_MARGIN)
        self._target_step = vbox(0, field_row(self._target_label, self._target.widget), self._help)
        self._kinds_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._kinds = vbox(0)
        self._choose_step = vbox(0, self._kinds_label, self._kinds)
        self._changes_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        install_styles()
        self._changes = spaced(mono("transfer-form-changes", wrap=True), EDITOR_MARGIN)
        self._nothing = caption(EDITOR_MARGIN, name="transfer-form-nothing")
        self._done = caption(EDITOR_MARGIN, "at-accent-text", name="transfer-form-done")
        self._result_step = vbox(0, self._changes_label, self._changes, self._nothing, self._done)
        self._error = caption(EDITOR_MARGIN, "at-critical", name="transfer-form-error")
        content = vbox(0, self._target_step, self._choose_step, self._result_step, self._error)
        content.set_name("transfer-form")
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        t = sheet.t
        self._target_label.set_label(t.transfer_target_field)
        self._kinds_label.set_label(t.transfer_kinds_field)
        self._changes_label.set_label(t.sync_changes_field)
        self._nothing.set_label(t.sync_nothing)
        binder.watch(editor, "help", self._show_help)
        binder.watch(editor, ("targets", "selected_target"), self._target.refresh)
        binder.watch(editor, "kinds", self._rebuild_kinds)
        binder.watch(editor, ("changes", "changes_text", "has_changes", "show_nothing"), self._show_changes)
        binder.watch(editor, ("error", "has_error"), self._show_error)
        binder.watch(editor, ("done", "has_done"), self._show_done)
        binder.watch(sheet, "step", self._show_step)

    def _show_step(self) -> None:
        step = self._sheet.step
        self._target_step.set_visible(step == TransferStep.TARGET)
        self._choose_step.set_visible(step == TransferStep.CHOOSE)
        self._result_step.set_visible(self._sheet.is_result_step)

    def _show_help(self) -> None:
        editor = self._sheet.transfer
        self._help.set_label(editor.help)
        self._help.set_visible(len(editor.help) > 0)

    def _show_changes(self) -> None:
        editor = self._sheet.transfer
        self._changes.set_label(editor.changes_text)
        self._changes.set_visible(editor.has_changes)
        self._changes_label.set_visible(editor.has_changes)
        self._nothing.set_visible(editor.show_nothing)

    def _show_error(self) -> None:
        editor = self._sheet.transfer
        self._error.set_label(editor.error or "")
        self._error.set_visible(editor.has_error)

    def _show_done(self) -> None:
        editor = self._sheet.transfer
        self._done.set_label(editor.done)
        self._done.set_visible(editor.has_done)
        self._show_changes()

    def _rebuild_kinds(self) -> None:
        self._kind_binder.release()
        kinds = self._sheet.transfer.kinds
        self._kinds_label.set_visible(len(kinds) > 0)
        fill(self._kinds, [self._kind(choice) for choice in kinds])

    def _kind(self, choice: TransferKindChoice) -> Gtk.Widget:
        button = check_button(f"transfer-kind:{choice.kind.value}", choice.text)
        check = Check(button, lambda: choice.is_checked, choice.toggle)
        self._kind_binder.watch(choice, "is_checked", check.refresh)
        return tag_model(button, choice)


class FolderExtras:
    """What a new subscription's form has besides the master's items: the machine's subscriptions as sources of skills,
    rules and MCP servers with what the ticked ones would copy, and Connect to common memory. The settings' form
    (`prefix` "folder-form") and the Add subscription window ("add-subscription") share it."""

    def __init__(self, editor: AddFolderEditor, binder: Binder, prefix: str) -> None:
        self._editor = editor
        self._source_binder = binder.child()
        self._sources_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._sources = vbox(0)
        self._sources_help = caption(EDITOR_MARGIN)
        self._preview_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        install_styles()
        self._preview = spaced(mono(f"{prefix}-sources-preview", wrap=True), EDITOR_MARGIN)
        self._nothing = caption(EDITOR_MARGIN, name=f"{prefix}-sources-nothing")
        self._sources_box = vbox(
            0, self._sources_label, self._sources, self._sources_help, self._preview_label, self._preview, self._nothing
        )
        self._sources_box.set_name(f"{prefix}-sources")
        self._memory = spaced(check_button(f"{prefix}-memory"), EDITOR_MARGIN)
        self._memory_check = Check(self._memory, lambda: editor.connect_memory, editor.toggle_memory)
        self.widget = vbox(0, self._sources_box, self._memory)
        binder.watch(editor, ("sources", "has_sources"), self._rebuild_sources)
        binder.watch(editor, ("sources_preview", "has_sources_preview", "show_sources_nothing"), self._show_preview)
        binder.watch(editor, ("show_memory", "connect_memory"), self._show_memory)

    def set_texts(self, t: Texts) -> None:
        self._sources_label.set_label(t.add_sources_field)
        self._sources_help.set_label(t.add_sources_help)
        self._preview_label.set_label(t.add_sources_preview_field)
        self._nothing.set_label(t.add_sources_nothing)
        self._memory.set_label(t.memory_connect)

    def _show_preview(self) -> None:
        editor = self._editor
        self._preview.set_label(editor.sources_preview)
        self._preview.set_visible(editor.has_sources_preview)
        self._preview_label.set_visible(editor.has_sources_preview)
        self._nothing.set_visible(editor.show_sources_nothing)

    def _show_memory(self) -> None:
        self._memory.set_visible(self._editor.show_memory)
        self._memory_check.refresh()

    def _rebuild_sources(self) -> None:
        self._source_binder.release()
        self._sources_box.set_visible(self._editor.has_sources)
        fill(self._sources, [self._source(source) for source in self._editor.sources])

    def _source(self, source: SourceChoice) -> Gtk.Widget:
        button = check_button(f"source:{source.id}", source.text)
        check = Check(button, lambda: source.is_checked, source.toggle)
        self._source_binder.watch(source, "is_checked", check.refresh)
        return tag_model(button, source)
