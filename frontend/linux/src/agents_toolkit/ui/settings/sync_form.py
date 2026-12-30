"""The sync with the master in its sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/Sheets/SyncSheet.xaml): Choose shows what the sync does and the items to tick; Review and Done the
changes they make one to a line (or that nothing would) and then what the sync did. The frame (sheet_frame.py) has the
title, the path and the buttons."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.settings.editors import SeedChoice
from agents_toolkit.presentation.settings.sheets.sync_sheet import SyncSheet, SyncStep
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.machines.form import mono
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder, Check, check_button
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, FIELD_LABEL_MARGIN, caption, spaced
from agents_toolkit.ui.widgets import fill, label, vbox


class SyncSheetView:
    def __init__(self, sheet: SyncSheet, binder: Binder) -> None:
        self._sheet = sheet
        editor = sheet.sync
        self._choice_binder = binder.child()
        self._help = caption(EDITOR_MARGIN)
        self._items_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._choices = vbox(0)
        self._choose = vbox(0, self._help, self._items_label, self._choices)
        self._changes_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        install_styles()
        self._changes = spaced(mono("sync-form-changes", wrap=True), EDITOR_MARGIN)
        self._nothing = caption(EDITOR_MARGIN, name="sync-form-nothing")
        self._done = caption(EDITOR_MARGIN, "at-accent-text", name="sync-form-done")
        self._review = vbox(0, self._changes_label, self._changes, self._nothing, self._done)
        self._error = caption(EDITOR_MARGIN, "at-critical", name="sync-form-error")
        content = vbox(0, self._choose, self._review, self._error)
        content.set_name("sync-form")
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        t = sheet.t
        self._items_label.set_label(t.sync_items_field)
        self._changes_label.set_label(t.sync_changes_field)
        self._nothing.set_label(t.sync_nothing)
        binder.watch(editor, "help", lambda: self._help.set_label(editor.help))
        binder.watch(editor, "choices", self._rebuild_choices)
        binder.watch(editor, ("changes", "changes_text", "has_changes", "show_nothing"), self._show_changes)
        binder.watch(editor, ("error", "has_error"), self._show_error)
        binder.watch(editor, ("done", "has_done"), self._show_done)
        binder.watch(sheet, "step", self._show_step)

    def _show_step(self) -> None:
        choosing = self._sheet.step == SyncStep.CHOOSE
        self._choose.set_visible(choosing)
        self._review.set_visible(not choosing)

    def _show_changes(self) -> None:
        editor = self._sheet.sync
        self._changes.set_label(editor.changes_text)
        self._changes.set_visible(editor.has_changes)
        self._changes_label.set_visible(editor.has_changes)
        self._nothing.set_visible(editor.show_nothing)

    def _show_error(self) -> None:
        editor = self._sheet.sync
        self._error.set_label(editor.error or "")
        self._error.set_visible(editor.has_error)

    def _show_done(self) -> None:
        editor = self._sheet.sync
        self._done.set_label(editor.done)
        self._done.set_visible(editor.has_done)
        self._show_changes()

    def _rebuild_choices(self) -> None:
        self._choice_binder.release()
        choices = self._sheet.sync.choices
        self._items_label.set_visible(len(choices) > 0)
        fill(self._choices, [self._choice(choice) for choice in choices])

    def _choice(self, choice: SeedChoice) -> Gtk.Widget:
        button = check_button(f"seed:{choice.item.key}", choice.text)
        check = Check(button, lambda: choice.is_checked, choice.toggle)
        self._choice_binder.watch(choice, "is_checked", check.refresh)
        return tag_model(button, choice)
