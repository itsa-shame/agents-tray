"""The sync with the master under the agents table (UI/Components/Settings/SettingsView.xaml, the sync form): the title
(which way), the help, the items to tick, the changes they make one to a line, then Sync and what it did."""

from __future__ import annotations

from gi.repository import Gtk

from agents_tray.presentation.settings.editors import SeedChoice
from agents_tray.presentation.settings.sync_editor import SyncEditor
from agents_tray.presentation.texts import Texts
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind
from agents_tray.ui.machines.form import mono
from agents_tray.ui.machines.style import install_styles
from agents_tray.ui.settings.controls import Binder, Check, check_button
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FIELD_LABEL_MARGIN,
    FORM_BUTTON_SPACING,
    FORM_BUTTONS_MARGIN,
    caption,
    form_button,
    spaced,
    tree_form,
)
from agents_tray.ui.widgets import fill, hbox, label, vbox


class SyncForm:
    def __init__(self, editor: SyncEditor, binder: Binder) -> None:
        self._editor = editor
        self._choice_binder = binder.child()
        self._title = label("", "at-body", "at-strong", name="sync-form-title")
        self._help = caption(EDITOR_MARGIN)
        self._items_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        self._choices = vbox(0)
        self._changes_label = spaced(label("", "at-body"), FIELD_LABEL_MARGIN)
        install_styles()
        self._changes = spaced(mono("sync-form-changes", wrap=True), EDITOR_MARGIN)
        self._nothing = caption(EDITOR_MARGIN, name="sync-form-nothing")
        self._error = caption(EDITOR_MARGIN, "at-critical", name="sync-form-error")
        self._done = caption(EDITOR_MARGIN, "at-accent-text", name="sync-form-done")
        self._apply = form_button(ButtonKind.ACCENT, editor.apply, "sync-form-apply")
        self._cancel = form_button(ButtonKind.STANDARD, editor.cancel, "sync-form-cancel")
        buttons = spaced(hbox(FORM_BUTTON_SPACING, self._apply, self._cancel), FORM_BUTTONS_MARGIN)
        buttons.set_halign(Gtk.Align.END)
        self.widget = tree_form(
            self._title,
            self._help,
            self._items_label,
            self._choices,
            self._changes_label,
            self._changes,
            self._nothing,
            self._error,
            self._done,
            buttons,
        )
        self.widget.set_name("sync-form")
        binder.watch(editor, ("title", "help"), self._show_heading)
        binder.watch(editor, "choices", self._rebuild_choices)
        binder.watch(editor, ("changes", "changes_text", "has_changes", "show_nothing"), self._show_changes)
        binder.watch(editor, ("error", "has_error"), self._show_error)
        binder.watch(editor, ("done", "has_done", "close_text"), self._show_done)
        binder.watch(editor, ("busy", "can_apply"), lambda: self._apply.set_sensitive(editor.can_apply))

    def set_texts(self, t: Texts) -> None:
        self._items_label.set_label(t.sync_items_field)
        self._changes_label.set_label(t.sync_changes_field)
        self._nothing.set_label(t.sync_nothing)
        self._apply.set_text(t.sync_apply)

    def _show_heading(self) -> None:
        self._title.set_label(self._editor.title)
        self._help.set_label(self._editor.help)

    def _show_changes(self) -> None:
        editor = self._editor
        self._changes.set_label(editor.changes_text)
        self._changes.set_visible(editor.has_changes)
        self._changes_label.set_visible(editor.has_changes)
        self._nothing.set_visible(editor.show_nothing)

    def _show_error(self) -> None:
        self._error.set_label(self._editor.error or "")
        self._error.set_visible(self._editor.has_error)

    def _show_done(self) -> None:
        editor = self._editor
        self._done.set_label(editor.done)
        self._done.set_visible(editor.has_done)
        self._cancel.set_text(editor.close_text)
        self._show_changes()

    def _rebuild_choices(self) -> None:
        self._choice_binder.release()
        choices = self._editor.choices
        self._items_label.set_visible(len(choices) > 0)
        fill(self._choices, [self._choice(choice) for choice in choices])

    def _choice(self, choice: SeedChoice) -> Gtk.Widget:
        button = check_button(f"seed:{choice.item.key}", choice.text)
        check = Check(button, lambda: choice.is_checked, choice.toggle)
        self._choice_binder.watch(choice, "is_checked", check.refresh)
        return tag_model(button, choice)
