"""The toolkit's sheet (ToolkitMergeSheet; the Windows client's Components/Toolkit/ToolkitMergeSheet.xaml): on
Conflicts, each conflict with a radio per variant and the chosen one's text under them (or that nothing differs); on
Changes, what each folder gets, as text; the refusal or the note that the folders changed meanwhile under both."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.toolkit.merge_sheet import ToolkitConflictRow, ToolkitMergeSheet
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.machines.form import mono
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder, Check, RadioGroup, check_button
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, caption, spaced
from agents_toolkit.ui.widgets import fill, label, vbox

_CONFLICT_SPACING = 12


class ToolkitSheetView:
    def __init__(self, sheet: ToolkitMergeSheet, binder: Binder) -> None:
        self._sheet = sheet
        self._rows = binder.child()
        install_styles()
        t = sheet.t
        self._help = caption(EDITOR_MARGIN)
        self._help.set_label(t.toolkit_choose_help)
        self._none = caption(EDITOR_MARGIN, name="toolkit-merge-no-conflicts")
        self._none.set_label(t.toolkit_no_conflicts)
        self._conflicts = vbox(_CONFLICT_SPACING)
        self._changes = mono("toolkit-merge-changes", wrap=True)
        self._no_changes = caption(EDITOR_MARGIN, name="toolkit-merge-no-changes")
        self._no_changes.set_label(t.toolkit_no_changes)
        self._error = caption(EDITOR_MARGIN, "at-caution", name="toolkit-merge-error")
        content = vbox(0, self._conflicts, self._changes, self._no_changes)
        scroller = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        scroller.set_child(spaced(content, EDITOR_MARGIN))
        frame = Gtk.Frame(child=scroller)
        self.widget = vbox(0, self._help, self._none, frame, self._error)
        self.widget.set_name("toolkit-merge")
        binder.watch(sheet, ("is_conflicts_step", "has_conflicts", "show_no_conflicts"), self._show_step)
        binder.watch(sheet, "conflicts", self._show_conflicts)
        binder.watch(sheet, ("changes_text", "show_no_changes", "is_changes_step"), self._show_changes)
        binder.watch(sheet, "error", self._show_error)

    def _show_step(self) -> None:
        sheet = self._sheet
        self._help.set_visible(sheet.is_conflicts_step and sheet.has_conflicts)
        self._none.set_visible(sheet.show_no_conflicts)
        self._conflicts.set_visible(sheet.is_conflicts_step)

    def _show_conflicts(self) -> None:
        self._rows.release()
        fill(self._conflicts, [self._conflict(row) for row in self._sheet.conflicts])
        self._show_step()

    def _conflict(self, row: ToolkitConflictRow) -> Gtk.Widget:
        title = label(row.title, "at-body-strong")
        group = RadioGroup()
        radios: list[Gtk.Widget] = []
        for variant in row.variants:
            button = check_button(variant.id, variant.label)
            Check(
                button,
                lambda variant=variant: row.chosen == variant.variant_id,
                lambda variant=variant: self._sheet.choose(row.conflict_id, variant.variant_id),
                group,
            )
            radios.append(tag_model(button, variant))
        text = mono(wrap=True)
        text.set_label(row.chosen_text)
        text.set_visible(bool(row.chosen_text))
        box = vbox(0, title, *radios, spaced(text, EDITOR_MARGIN))
        box.set_name(row.id)
        return box

    def _show_changes(self) -> None:
        sheet = self._sheet
        self._changes.set_label(sheet.changes_text)
        self._changes.set_visible(sheet.is_changes_step and bool(sheet.changes_text))
        self._no_changes.set_visible(sheet.show_no_changes)
        self._conflicts.set_visible(sheet.is_conflicts_step)

    def _show_error(self) -> None:
        self._error.set_label(self._sheet.error or "")
        self._error.set_visible(self._sheet.error is not None)
