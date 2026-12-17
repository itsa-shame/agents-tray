"""Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md; the Windows client's
Components/Toolkit/ToolkitPage.xaml): the help, the switch (ticking it opens the first merge in its sheet), what the
toolkit holds and when it last checked, every subscription with its own box, and the conflicts that wait with
Resolve…, which opens them in the sheet."""

from __future__ import annotations

from gi.repository import Gtk

from agents_tray.presentation.toolkit.view_model import ToolkitSubscriptionRow, ToolkitViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind
from agents_tray.ui.machines.style import install_styles
from agents_tray.ui.settings.controls import Binder, Check, check_button
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_LABEL_SPACING,
    HELP_MARGIN,
    SECTION_MARGIN,
    TABLE_HELP_MARGIN,
    caption,
    form_button,
    section_title,
    spaced,
)
from agents_tray.ui.widgets import fill, label, vbox

_FACT_ROW_SPACING = 4


class ToolkitPage(Gtk.Box):
    def __init__(self, model: ToolkitViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._row_binder = binder.child()
        install_styles()
        self._title = section_title()
        self._help = caption(HELP_MARGIN)
        self._enable = check_button("toolkit-enable")
        self._enable_check = Check(self._enable, lambda: model.is_enabled, model.toggle)
        self._error = caption(EDITOR_MARGIN, "at-caution", name="toolkit-error")
        self._counts = label("", "at-body", name="toolkit-counts")
        self._last_pass = label("", "at-body", name="toolkit-last-pass")
        self._counts_label = label("", "at-caption")
        self._last_pass_label = label("", "at-caption")
        self._facts = Gtk.Grid(column_spacing=FORM_LABEL_SPACING, row_spacing=_FACT_ROW_SPACING)
        spaced(self._facts, SECTION_MARGIN)
        self._facts.attach(self._counts_label, 0, 0, 1, 1)
        self._facts.attach(self._counts, 1, 0, 1, 1)
        self._facts.attach(self._last_pass_label, 0, 1, 1, 1)
        self._facts.attach(self._last_pass, 1, 1, 1, 1)
        self._subscriptions_title = label("", "at-body-strong")
        self._subscriptions = vbox(0)
        self._subscriptions_box = spaced(vbox(0, self._subscriptions_title, self._subscriptions), SECTION_MARGIN)
        self._subscriptions_box.set_name("toolkit-subscriptions")
        self._conflicts_title = label("", "at-body-strong")
        self._conflicts_help = caption(EDITOR_MARGIN)
        self._conflicts_list = label("", "at-body", name="toolkit-conflicts-list")
        self._conflicts_list.set_wrap(True)
        self._conflicts_list.set_selectable(True)
        self._resolve = spaced(form_button(ButtonKind.STANDARD, model.open_resolve, "toolkit-resolve"), EDITOR_MARGIN)
        self._resolve.set_halign(Gtk.Align.START)
        self._conflicts = spaced(
            vbox(0, self._conflicts_title, self._conflicts_help, self._conflicts_list, self._resolve), SECTION_MARGIN
        )
        self._conflicts.set_name("toolkit-conflicts")
        for child in (
            self._title,
            self._help,
            self._enable,
            self._error,
            self._facts,
            self._subscriptions_box,
            self._conflicts,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("is_enabled", "can_toggle", "counts_text", "last_pass_text"), self._show_switch)
        binder.watch(model, ("error", "has_error"), self._show_error)
        binder.watch(model, "subscriptions", self._show_subscriptions)
        binder.watch(model, ("conflicts_text", "has_conflicts"), self._show_conflicts)

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.settings_toolkit)
        self._help.set_label(t.toolkit_help)
        self._enable.set_label(t.toolkit_enable)
        self._counts_label.set_label(t.toolkit_entries_field)
        self._last_pass_label.set_label(t.toolkit_last_pass_field)
        self._subscriptions_title.set_label(t.toolkit_subscriptions_field)
        self._conflicts_title.set_label(t.toolkit_conflicts_title)
        self._conflicts_help.set_label(t.toolkit_conflicts_help)
        self._resolve.set_text(t.toolkit_resolve)

    def _show_switch(self) -> None:
        model = self._model
        self._enable_check.refresh()
        self._enable.set_sensitive(model.can_toggle)
        self._facts.set_visible(model.is_enabled)
        self._counts.set_label(model.counts_text)
        self._last_pass.set_label(model.last_pass_text)

    def _show_error(self) -> None:
        self._error.set_label(self._model.error or "")
        self._error.set_visible(self._model.has_error)

    def _show_subscriptions(self) -> None:
        self._row_binder.release()
        fill(self._subscriptions, [self._row(row) for row in self._model.subscriptions])

    def _row(self, row: ToolkitSubscriptionRow) -> Gtk.Widget:
        button = check_button(row.id, row.text)
        Check(button, lambda: row.is_checked, lambda: self._model.toggle_subscription(row))
        tag_model(button, row)
        note = caption(TABLE_HELP_MARGIN, "at-caution")
        note.set_label(row.note or "")
        note.set_visible(row.note is not None)
        return vbox(0, button, note)

    def _show_conflicts(self) -> None:
        self._conflicts_list.set_label(self._model.conflicts_text)
        self._conflicts.set_visible(self._model.has_conflicts)
