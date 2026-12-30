"""Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md; the Windows client's
Components/Toolkit/ToolkitPage.xaml): the help, the switch (ticking it opens the first merge in its sheet), what the
toolkit holds and when it last checked, the conflicts that wait with Resolve…, which opens them in the sheet, every
subscription with its own box, and the newest changes of its history (docs/toolkit-history/PLAN.md), whose All changes…
and Clear history… stand on top."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.toolkit.view_model import ToolkitSubscriptionRow, ToolkitViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder, Check, check_button
from agents_toolkit.ui.settings.layout import (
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
from agents_toolkit.ui.settings.toolkit_history_sheet import history_row_button
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_FACT_ROW_SPACING = 4
_HISTORY_ROW_SPACING = 2
_HISTORY_BUTTON_SPACING = 8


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
        self._history_title = label("", "at-body-strong")
        self._history_empty = caption(EDITOR_MARGIN, name="toolkit-history-empty")
        self._history_rows = vbox(_HISTORY_ROW_SPACING)
        self._history_rows.set_name("toolkit-history-list")
        self._history_all = form_button(ButtonKind.STANDARD, model.open_history, "toolkit-history-all")
        self._history_clear = form_button(ButtonKind.STANDARD, model.open_clear, "toolkit-history-clear")
        self._history_buttons = spaced(
            hbox(_HISTORY_BUTTON_SPACING, self._history_all, self._history_clear), EDITOR_MARGIN
        )
        self._history = spaced(vbox(0, self._history_title, self._history_empty, self._history_rows), SECTION_MARGIN)
        self._history.set_name("toolkit-history")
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
            # The history's buttons stand over whatever grows. What waits for a choice comes first, the history's rows
            # last: a longer list must not push a setting out of sight.
            self._history_buttons,
            self._conflicts,
            self._subscriptions_box,
            self._history,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("is_enabled", "can_toggle", "counts_text", "last_pass_text"), self._show_switch)
        binder.watch(model, ("error", "has_error"), self._show_error)
        binder.watch(model, "subscriptions", self._show_subscriptions)
        binder.watch(model, ("conflicts_text", "has_conflicts"), self._show_conflicts)
        binder.watch(model, ("has_info", "history_rows", "has_history", "shows_history_empty"), self._show_history)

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
        self._history_title.set_label(t.toolkit_history_field)
        self._history_empty.set_label(t.toolkit_history_empty)
        self._history_all.set_text(t.toolkit_history_all)
        self._history_clear.set_text(t.toolkit_history_clear)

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

    def _show_history(self) -> None:
        """The newest changes (also while the toolkit is off); a row opens it in the history's sheet."""
        model = self._model
        fill(
            self._history_rows,
            [history_row_button(row, lambda row=row: model.open_history(row.record_id)) for row in model.history_rows],
        )
        self._history.set_visible(model.has_info)
        self._history_buttons.set_visible(model.has_info)
        self._history_empty.set_visible(model.shows_history_empty)
        self._history_all.set_sensitive(model.has_history)
        self._history_clear.set_sensitive(model.has_history)
