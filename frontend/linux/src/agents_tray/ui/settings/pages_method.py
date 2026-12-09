"""Settings › Launch › Method (UI/Components/Settings/SettingsView.xaml, the Method page).

The apps agents start in, as radio rows (the default one checked) with the app's icon; an IDE with its plugin's state,
"Install Plugin" and what the last install said; then each subscription's own method in a table. While a chosen IDE
lacks the plugin a red line says so, and OK / Apply wait (the view model's can_save).
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_tray.presentation.settings.rows import LaunchMethodRow, SubscriptionMethodRow
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.protocol.models import StopAction
from agents_tray.ui.app_icon import AppIcon
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton
from agents_tray.ui.settings.controls import Binder, Check, OptionRow, RadioGroup, Select
from agents_tray.ui.settings.layout import (
    HELP_MARGIN,
    SECTION_MARGIN,
    SELECT_WIDTH,
    TABLE_CELL_PADDING,
    TABLE_HELP_MARGIN,
    TABLE_LABEL_MARGIN,
    caption,
    section_title,
    set_match,
    spaced,
    table,
)
from agents_tray.ui.widgets import fill, hbox, label, vbox

_ICON_SIZE = 20
_ROW_SPACING = 8
_APPS_SPACING = 4
_NOTE_MARGIN = (28, 0, 0, 0)
"""Under a radio's text: past its mark."""


class MethodPage(Gtk.Box):
    def __init__(self, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        self._title = section_title()
        self._help = caption(HELP_MARGIN)
        self._searching = caption((0, 0, 0, 0), "at-tertiary")
        self._apps = vbox(_APPS_SPACING)
        self._apps.set_name("method-apps")
        self._blocked = caption(TABLE_HELP_MARGIN, "at-critical", name="method-blocked")
        self._subscriptions_label = spaced(label("", "at-body"), TABLE_LABEL_MARGIN)
        self._subscription_rows = vbox(0)
        self._subscription_rows.set_name("method-subscriptions")
        self._subscriptions_help = caption(TABLE_HELP_MARGIN)
        self._subscriptions = spaced(
            vbox(0, self._subscriptions_label, table(self._subscription_rows), self._subscriptions_help), SECTION_MARGIN
        )
        self._stop_label = spaced(label("", "at-body"), SECTION_MARGIN)
        self._stop_tab = OptionRow("stop-close-tab")
        self._stop_window = OptionRow("stop-close-window")
        self._stop_help = caption(HELP_MARGIN, name="stop-action-help")
        stop_group = RadioGroup()
        Check(
            self._stop_tab.button,
            lambda: model.stop_closes_tab,
            lambda: model.choose_stop_action(StopAction.CLOSE_TAB),
            stop_group,
        )
        Check(
            self._stop_window.button,
            lambda: model.stop_closes_window,
            lambda: model.choose_stop_action(StopAction.CLOSE_WINDOW),
            stop_group,
        )
        self._group = RadioGroup()
        self._items: dict[str, LaunchMethodRow] = {}
        self._lines: tuple[_SubscriptionLine, ...] = ()
        self._subscription_items: dict[str, SubscriptionMethodRow] = {}
        for child in (
            self._title,
            self._help,
            self._searching,
            self._apps,
            self._blocked,
            self._subscriptions,
            self._stop_label,
            self._stop_tab.button,
            self._stop_window.button,
            self._stop_help,
        ):
            self.append(child)
        binder.watch(model, ("stop_closes_tab", "stop_closes_window"), stop_group.refresh)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "method_rows", self._rebuild_apps)
        binder.watch(model, "subscription_method_rows", self._rebuild_subscriptions)
        binder.watch(
            model,
            ("is_searching_apps", "is_method_blocked", "method_blocked_text", "has_subscription_method_rows"),
            self._show_state,
        )
        binder.watch(model, "highlight", lambda: set_match(self._title, model.highlight.methods))

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.method_default_title)
        self._help.set_label(t.method_help)
        self._searching.set_label(t.method_searching)
        self._subscriptions_label.set_label(t.subscriptions_field)
        self._subscriptions_help.set_label(t.method_subscriptions_help)
        self._stop_label.set_label(t.stop_action_field)
        self._stop_tab.show(t.stop_close_tab)
        self._stop_window.show(t.stop_close_window)
        self._stop_help.set_label(t.stop_action_help)

    def _show_state(self) -> None:
        model = self._model
        self._searching.set_visible(model.is_searching_apps)
        self._blocked.set_label(model.method_blocked_text)
        self._blocked.set_visible(model.is_method_blocked)
        self._subscriptions.set_visible(model.has_subscription_method_rows)

    def _rebuild_apps(self) -> None:
        rows = self._model.method_rows
        self._items = {row.id: row for row in rows}
        self._group = RadioGroup()
        fill(self._apps, [self._app_row(row) for row in rows])

    def _app_row(self, row: LaunchMethodRow) -> Gtk.Widget:
        """An app: its icon, a radio with its name and where it is, its plugin's state and note, "Install Plugin"."""
        model = self._model
        app_id = row.id
        icon = AppIcon(_ICON_SIZE)
        icon.show_app(row.app)
        option = OptionRow("choose")
        option.show(row.name, row.detail)
        option.button.set_hexpand(True)

        def is_checked() -> bool:
            current = self._items.get(app_id)
            return current is not None and current.is_default

        Check(option.button, is_checked, lambda: model.choose_default_method(app_id), self._group)
        texts = vbox(0, option.button)
        if row.has_helper_text:
            state = caption(_NOTE_MARGIN, "at-tertiary", name="plugin-state")
            state.set_label(row.helper_text)
            texts.append(state)
        if row.has_note:
            note = caption(_NOTE_MARGIN, name="plugin-note")
            note.set_label(row.note)
            texts.append(note)
        line = hbox(_ROW_SPACING, icon, texts)
        if row.show_install:
            install = CardButton(
                ButtonKind.STANDARD,
                row.install_text,
                on_click=lambda: model.install_helper(app_id),
                name="install-plugin",
            )
            install.set_valign(Gtk.Align.CENTER)
            install.set_sensitive(row.can_install)
            line.append(install)
        line.set_name(f"method:{app_id}")
        return tag_model(line, row)

    def _rebuild_subscriptions(self) -> None:
        """The subscriptions' rows; the same subscriptions keep their rows (a select is not torn down from inside
        its own choice)."""
        items = self._model.subscription_method_rows
        self._subscription_items = {item.key: item for item in items}
        if tuple(item.key for item in items) == tuple(line.key for line in self._lines):
            for line in self._lines:
                line.show(self._subscription_items[line.key])
            return
        self._lines = tuple(
            _SubscriptionLine(item, self._subscription_item, self._model.choose_subscription_method) for item in items
        )
        fill(self._subscription_rows, [line.widget for line in self._lines])

    def _subscription_item(self, key: str) -> SubscriptionMethodRow | None:
        """The row as the view model shows it now: a choice replaces the rows (and this map), so the lines look it up
        here rather than keep the map they were built with."""
        return self._subscription_items.get(key)


class _SubscriptionLine:
    """A subscription's row: its name and a select of the default and the apps."""

    def __init__(
        self,
        item: SubscriptionMethodRow,
        current: Callable[[str], SubscriptionMethodRow | None],
        choose: Callable[[str], None],
    ) -> None:
        self.key = item.key

        def options() -> tuple[SelectOption[str], ...]:
            shown = current(self.key)
            return shown.options if shown is not None else ()

        def selected() -> str | None:
            shown = current(self.key)
            return shown.selected if shown is not None else None

        self._name = label(item.name, "at-body")
        self._name.set_hexpand(True)
        self._name.set_valign(Gtk.Align.CENTER)
        self._choice = Select(options, selected, choose, name="choice", width=SELECT_WIDTH)
        self.widget = spaced(hbox(0, self._name, self._choice.widget), TABLE_CELL_PADDING)
        self.widget.set_name(f"subscription-method:{item.key}")
        tag_model(self.widget, item)

    def show(self, item: SubscriptionMethodRow) -> None:
        tag_model(self.widget, item)
        self._name.set_label(item.name)
        self._choice.refresh()
