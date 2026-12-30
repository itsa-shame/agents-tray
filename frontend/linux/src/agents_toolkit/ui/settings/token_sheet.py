"""The page of a token's sheet (TokenSheet; the Windows client's Components/Mcp/TokenSheet.xaml): its name, what an
agent with it may do (sending a prompt under opening a session, which it needs), the skill about it, and the
subscriptions that have it, in two columns so that six of them stand in the sheet as it opens; only the help is under
them, so the skill is above. Enter in the name keeps the token."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.domain.agent_tokens import MAX_NAME_LENGTH
from agents_toolkit.presentation.settings.sheets.token_sheet import TokenSheet
from agents_toolkit.presentation.settings.tokens_page import TokenSubscriptionRow
from agents_toolkit.ui.settings.controls import Binder, Check, OptionRow, TextField, on_activate, text_box
from agents_toolkit.ui.settings.layout import (
    EDITOR_MARGIN,
    FIELD_LABEL_MARGIN,
    NESTED_MARGIN,
    TABLE_HELP_MARGIN,
    caption,
    field_row,
    spaced,
)
from agents_toolkit.ui.widgets import label, vbox


class TokenSheetView:
    def __init__(self, sheet: TokenSheet, binder: Binder) -> None:
        self._sheet = sheet
        t = sheet.t
        self._name = text_box("token-name", MAX_NAME_LENGTH)
        self._name_field = TextField(self._name, lambda: sheet.name, self._put_name)
        on_activate(self._name, sheet.primary)
        self._problem = caption(EDITOR_MARGIN, "at-critical", name="token-problem")
        opens = OptionRow("token-open")
        opens.show(t.agents_open_sessions)
        self._send = OptionRow("token-send")
        self._send.show(t.agents_send_prompts)
        spaced(self._send.button, NESTED_MARGIN)
        headless = OptionRow("token-headless")
        headless.show(t.agents_run_headless)
        self._rights = (
            Check(opens.button, lambda: sheet.allowed.open, sheet.toggle_open),
            Check(self._send.button, lambda: sheet.allowed.send, sheet.toggle_send),
            Check(headless.button, lambda: sheet.allowed.headless, sheet.toggle_headless),
        )
        skill = OptionRow("token-skill")
        skill.show(t.token_skill)
        spaced(skill.button, EDITOR_MARGIN)
        self._skill = Check(skill.button, lambda: sheet.skill, sheet.toggle_skill)
        rights_help = caption(TABLE_HELP_MARGIN)
        rights_help.set_label(t.agent_sessions_help)
        subscriptions = Gtk.Grid(column_homogeneous=True)
        subscriptions.set_name("token-subscriptions")
        self._subscriptions = tuple(self._subscription(item) for item in sheet.subscription_rows)
        half = (len(self._subscriptions) + 1) // 2
        for index, check in enumerate(self._subscriptions):
            check.button.set_valign(Gtk.Align.START)
            subscriptions.attach(check.button, index // half, index % half, 1, 1)
        self._name.set_hexpand(True)
        content = vbox(
            0,
            field_row(label(t.add_name, "at-body"), self._name),
            self._problem,
            spaced(label(t.agent_sessions_field, "at-body"), FIELD_LABEL_MARGIN),
            opens.button,
            self._send.button,
            headless.button,
            skill.button,
            spaced(label(t.token_subscriptions_field, "at-body"), FIELD_LABEL_MARGIN),
            subscriptions,
            rights_help,
        )
        self.widget = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        self.widget.set_child(content)
        binder.watch(sheet, "name", self._name_field.refresh)
        binder.watch(sheet, ("problem", "has_problem"), self._show_problem)
        binder.watch(sheet, "allowed", self._show_rights)
        binder.watch(sheet, "skill", self._skill.refresh)
        binder.watch(sheet, "subscription_rows", self._show_subscriptions)

    def _subscription(self, item: TokenSubscriptionRow) -> Check:
        """A subscription's box; the rows stay the same while the sheet is open, only their ticks change."""
        sheet = self._sheet
        option = OptionRow(item.row_id)
        option.show(item.text, item.note)
        return Check(
            option.button,
            lambda: any(shown.id == item.id and shown.is_checked for shown in sheet.subscription_rows),
            lambda: sheet.toggle_subscription(item.id),
        )

    def _put_name(self, text: str) -> None:
        self._sheet.name = text

    def _show_problem(self) -> None:
        self._problem.set_label(self._sheet.problem)
        self._problem.set_visible(self._sheet.has_problem)

    def _show_rights(self) -> None:
        for check in self._rights:
            check.refresh()
        self._send.button.set_sensitive(self._sheet.allowed.open)

    def _show_subscriptions(self) -> None:
        for check in self._subscriptions:
            check.refresh()
