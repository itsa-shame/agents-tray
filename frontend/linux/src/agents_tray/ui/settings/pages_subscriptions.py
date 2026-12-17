"""The agents page, like an IDE's table settings (UI/Components/Settings/SettingsView.xaml, Subscriptions).

The machine and agent type selects, then the table of its subscriptions or login (toolbar "+ − ✎", the master's
buttons and Copy to…, column headers, rows with the default's radio; a click selects a row, a double click opens its
sheet; the master is marked after its name) and the help. "+" opens the Add subscription window; ✎, the sync with the
master and the copy to another agent open sheets over the window (docs/settings-sheets/PLAN.md; sheet_bodies.py).
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_tray.design import icons
from agents_tray.presentation.settings.rows import SubscriptionRow
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton
from agents_tray.ui.settings.controls import Binder, Check, DoubleTap, RadioGroup, Select, check_button, on_every_tap
from agents_tray.ui.settings.layout import (
    DEFAULT_COLUMN,
    EDITOR_MARGIN,
    FORM_BUTTON_SPACING,
    PLAN_COLUMN,
    SELECT_WIDTH,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    Header,
    caption,
    cell,
    cell_label,
    empty_note,
    field_row,
    match_label,
    row,
    set_match,
    spaced,
    table,
    table_line,
    toolbar,
)
from agents_tray.ui.settings.machine_select import MachineSelect
from agents_tray.ui.widgets import fill, hbox, label, vbox


class SubscriptionsPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._taps = DoubleTap()
        self._machine = MachineSelect(
            "subscriptions",
            lambda: model.machine_options,
            lambda: model.selected_subscriptions_machine,
            model.choose_subscriptions_machine,
        )
        self._agent_field = label("", "at-body")
        self._agent = Select(
            lambda: model.agent_type_options,
            lambda: model.selected_agent_type,
            model.choose_agent_type,
            name="subscriptions-agent",
            width=SELECT_WIDTH,
        )
        self._table_label = spaced(match_label("at-body"), TABLE_LABEL_MARGIN)
        self._add = CardButton(ButtonKind.ICON, icon=icons.PLUS, on_click=model.add_row, name="subscriptions-add")
        self._remove = CardButton(
            ButtonKind.ICON, icon=icons.MINUS, on_click=model.remove_row, name="subscriptions-remove"
        )
        self._edit = CardButton(
            ButtonKind.ICON, icon=icons.RENAME, on_click=model.edit_row, name="subscriptions-rename"
        )
        self._make_master = CardButton(ButtonKind.TEXT, on_click=model.make_master, name="subscriptions-make-master")
        self._take = CardButton(ButtonKind.TEXT, on_click=model.take_from_master, name="subscriptions-take-from-master")
        self._give = CardButton(ButtonKind.TEXT, on_click=model.give_to_master, name="subscriptions-give-to-master")
        # Skills, rules, MCP servers and the instructions into a subscription of another agent.
        self._transfer_button = CardButton(
            ButtonKind.TEXT, on_click=model.start_transfer, name="subscriptions-transfer"
        )
        self._error = caption(EDITOR_MARGIN, "at-critical", name="subscriptions-error")
        self._header = Header((DEFAULT_COLUMN, None, PLAN_COLUMN))
        self._header_line = table_line()
        self._rows = vbox(0)
        self._rows.set_name("subscriptions-rows")
        self._empty = empty_note("subscriptions-empty")
        self._help = caption(TABLE_HELP_MARGIN, name="subscriptions-help")
        subscriptions = table(
            toolbar(
                self._add,
                self._remove,
                self._edit,
                self._make_master,
                self._take,
                self._give,
                self._transfer_button,
            ),
            table_line(),
            self._header.widget,
            self._header_line,
            self._rows,
            self._empty,
        )
        for child in (
            self._machine.widget,
            field_row(self._agent_field, self._agent.widget),
            self._table_label,
            subscriptions,
            self._error,
            self._help,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("machine_options", "selected_subscriptions_machine"), self._machine.refresh)
        binder.watch(
            model,
            ("has_servers", "subscriptions_machine_note", "has_subscriptions_machine_note"),
            lambda: self._machine.show(model.has_servers, model.subscriptions_machine_note),
        )
        binder.watch(model, ("agent_type_options", "selected_agent_type"), self._agent.refresh)
        binder.watch(model, "rows", self._rebuild)
        binder.watch(
            model,
            ("has_rows", "has_no_rows", "empty_text", "add_tip", "can_remove_row", "can_edit_row"),
            self._show_state,
        )
        binder.watch(model, ("can_make_master", "can_sync", "can_transfer"), self._show_master)
        binder.watch(
            model,
            ("subscriptions_error", "has_subscriptions_error"),
            lambda: self._show_error(model.subscriptions_error),
        )
        binder.watch(model, "highlight", lambda: set_match(self._table_label, model.highlight.subscriptions))

    def _texts(self) -> None:
        t = self._model.t
        self._machine.set_texts(t.machine_select_field)
        self._agent_field.set_label(t.agent_field)
        self._table_label.set_label(t.subscriptions_field)
        self._remove.set_tooltip_text(t.remove_account)
        self._edit.set_tooltip_text(t.edit_subscription)
        self._header.set_texts(t.column_default, t.column_name, t.column_plan)
        self._help.set_label(t.subscriptions_help)
        self._make_master.set_text(t.make_master)
        self._take.set_text(t.take_from_master)
        self._give.set_text(t.give_to_master)
        self._transfer_button.set_text(t.transfer_button)

    def _show_master(self) -> None:
        self._make_master.set_sensitive(self._model.can_make_master)
        self._take.set_sensitive(self._model.can_sync)
        self._give.set_sensitive(self._model.can_sync)
        self._transfer_button.set_sensitive(self._model.can_transfer)

    def _show_error(self, error: str | None) -> None:
        self._error.set_label(error or "")
        self._error.set_visible(error is not None)

    def _show_state(self) -> None:
        model = self._model
        self._header.widget.set_visible(model.has_rows)
        self._header_line.set_visible(model.has_rows)
        self._empty.set_label(model.empty_text)
        self._empty.set_visible(model.has_no_rows)
        self._add.set_tooltip_text(model.add_tip)
        self._remove.set_sensitive(model.can_remove_row)
        self._edit.set_sensitive(model.can_edit_row)

    def _rebuild(self) -> None:
        group = RadioGroup()
        fill(self._rows, [self._row(item, group) for item in self._model.rows])

    def _row(self, item: SubscriptionRow, group: RadioGroup) -> Gtk.Widget:
        model = self._model
        account = item.id
        radio = check_button("default")
        Check(radio, lambda: item.is_default, lambda: model.choose_default(account), group)
        name = match_label("at-body")
        name.set_label(item.name)
        set_match(name, item.is_match)
        plan = cell_label("at-secondary")
        plan.set_label(item.plan)
        name_box = hbox(FORM_BUTTON_SPACING, name)
        if item.is_master:
            name_box.append(label(item.master_text, "at-caption", name="master"))
        name_cell = cell(name_box, None, "name")
        on_every_tap(name_cell, lambda: self._tap_name(account))
        widget = row(
            [
                cell(radio, DEFAULT_COLUMN),
                name_cell,
                cell(plan, PLAN_COLUMN, "plan", lambda: model.select_row(account)),
            ],
            selected=item.is_selected,
            name=f"subscription:{account}",
        )
        return tag_model(widget, item)

    def _tap_name(self, account: str) -> None:
        if self._taps.is_double(account):
            self._model.open_subscription(account)
        else:
            self._model.select_row(account)
