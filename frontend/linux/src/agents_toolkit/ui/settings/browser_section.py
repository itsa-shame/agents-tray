"""The browser profile controls (UI/Components/Settings/SettingsView.xaml, `subscriptions-browser`;
UI/Components/Subscriptions/AddSubscriptionView.xaml, `add-subscription-browser`; docs/chrome-profiles/PLAN.md): the
profile select, Open browser, New profile, the note when neither browser was found and what the profile does for the
agent. The settings page and the Add subscription window each bind one to their own view model's members."""

from __future__ import annotations

from collections.abc import Callable, Sequence

from gi.repository import Gtk

from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.controls import Select
from agents_toolkit.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_LABEL_SPACING,
    FORM_MARGIN,
    SELECT_WIDTH,
    TABLE_HELP_MARGIN,
    caption,
    spaced,
)
from agents_toolkit.ui.widgets import hbox, label, vbox

# Twice a select's width: "Google Chrome · Work (Profile 2) · Claude in Chrome" fits without its "…".
_PROFILE_SELECT_WIDTH = 2 * SELECT_WIDTH


class BrowserSection:
    """The profile's label, select, [Open browser] and New profile, then the note and the help. `prefix` names the
    controls for the tests (`subscriptions` / `add-subscription`); `open_browser` None leaves Open browser out (the
    Add subscription window has none)."""

    def __init__(
        self,
        prefix: str,
        options: Callable[[], Sequence[SelectOption[str]]],
        selected: Callable[[], str],
        choose: Callable[[str], None],
        open_browser: Callable[[], None] | None,
        new_profile: Callable[[], None],
        *,
        open_name: str | None = None,
    ) -> None:
        self._field = label("", "at-body")
        self._select = Select(options, selected, choose, name=f"{prefix}-browser-profile", width=_PROFILE_SELECT_WIDTH)
        self._open: CardButton | None = (
            CardButton(ButtonKind.TEXT, on_click=open_browser, name=open_name) if open_browser is not None else None
        )
        self._new = CardButton(ButtonKind.TEXT, on_click=new_profile, name=f"{prefix}-new-browser-profile")
        self._none = caption(EDITOR_MARGIN, "at-caution", name=f"{prefix}-no-browsers")
        self._help = caption(TABLE_HELP_MARGIN, name=f"{prefix}-browser-help")
        self._field.set_valign(Gtk.Align.CENTER)
        controls: list[Gtk.Widget] = [self._field, self._select.widget]
        if self._open is not None:
            controls.append(self._open)
        controls.append(self._new)
        self.widget = vbox(0, spaced(hbox(FORM_LABEL_SPACING, *controls), FORM_MARGIN), self._none, self._help)
        self.widget.set_name(f"{prefix}-browser")

    def set_texts(self, t: Texts) -> None:
        self._field.set_label(t.browser_profile_field)
        self._none.set_label(t.no_browsers)
        self._new.set_text(t.new_browser_profile)
        if self._open is not None:
            self._open.set_text(t.open_browser)

    def refresh_options(self) -> None:
        self._select.refresh()

    def set_help(self, text: str) -> None:
        self._help.set_label(text)
        self._help.set_visible(bool(text))

    def set_state(self, *, no_browsers: bool, can_create: bool, can_open: bool = False) -> None:
        self._none.set_visible(no_browsers)
        self._new.set_sensitive(can_create)
        if self._open is not None:
            self._open.set_sensitive(can_open)
