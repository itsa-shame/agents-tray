"""The card (UI/Components/Card/CardPage.xaml(.cs)).

A title strip, then sections cut by dividers across the card: the launch line ("New agent" and its folder arrow),
subscriptions, active sessions, recent sessions ("History" opens the session history), and a footer with the gear.
Opened downward from a tray at the top of the screen, the card is mirrored: the footer first, the launch line last and
the title strip at the bottom. The add-subscription form takes the content's place. A menu layer and a tip layer lie
over everything (the controller attaches them).
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk, Pango

from agents_tray.design import icons
from agents_tray.presentation.card.view_model import CardViewModel
from agents_tray.presentation.history.items import RecentItem
from agents_tray.ui.automation import tag_model
from agents_tray.ui.card.sessions import TipRegistry, session_row
from agents_tray.ui.card.subscriptions import SubscriptionsView
from agents_tray.ui.card_window import CARD_WIDTH
from agents_tray.ui.controls import ButtonKind, CardButton, Glyph, MarkView
from agents_tray.ui.theme import Theme
from agents_tray.ui.widgets import divider, fill, hbox, label, margins, reorder, vbox

CAPTION_HEIGHT = 32
FOOTER_ICON_SIZE = 16
NAME_MAX_LENGTH = 32
_MIN_SCROLL = 96

type RecentRowFactory = Callable[[RecentItem], Gtk.Widget]


def _section(*children: Gtk.Widget) -> Gtk.Box:
    return vbox(0, *children)


class CardPage(Gtk.Overlay):
    def __init__(self, theme: Theme, model: CardViewModel, recent_row: RecentRowFactory) -> None:
        super().__init__()
        self._theme = theme
        self._model = model
        self._recent_row = recent_row
        self._tips: TipRegistry | None = None
        self.set_size_request(CARD_WIDTH, -1)
        # The card's controls show the view model (the page's BindingContext); the rows their own items.
        tag_model(self, model)

        self._surface = vbox(0)
        self._surface.add_css_class("at-surface")
        self.set_child(self._surface)

        # The title strip: mark, title, session summary.
        self._mark = MarkView(theme)
        self._app_title = label("", "at-title-bar")
        self._summary = label("", "at-caption", "at-tertiary", xalign=1.0)
        self._summary.set_hexpand(True)
        self._strip = hbox(0)
        self._strip.set_size_request(-1, CAPTION_HEIGHT)
        margins(self._strip, 16, 0, 16, 0)

        # The launch line, or the way to Installations without agents.
        self._no_agents_title = label("", "at-body", "at-strong")
        self._no_agents_text = label("", "at-caption", wrap=True)
        self._open_installations = CardButton(ButtonKind.ACCENT, on_click=model.request_installations)
        self._open_installations.set_halign(Gtk.Align.START)
        margins(self._open_installations, top=6)
        self._no_agents = vbox(4, self._no_agents_title, self._no_agents_text, self._open_installations)
        margins(self._no_agents, 10, 0, 10, 0)
        self._launch_name = label("", "at-body", name="card-launch-name")
        self._pin = Glyph(icons.PIN)
        margins(self._pin, 0, 0, 4, 0)
        self._default_folder = label("", "at-caption", ellipsize=Pango.EllipsizeMode.MIDDLE)
        self._default_folder.set_hexpand(True)
        # A launch on a server copying its folder there, or why the selected server cannot be reached.
        self._launch_note = label("", "at-caption", "at-caution", wrap=True, name="card-launch-note")
        # Wraps at the width the launch line gives it: a long reason must not cut New agent's text.
        self._launch_note.set_max_width_chars(1)
        where = vbox(0, self._launch_name, hbox(0, self._pin, self._default_folder), self._launch_note)
        where.set_hexpand(True)
        where.set_valign(Gtk.Align.CENTER)
        self._new_agent = CardButton(
            ButtonKind.ACCENT, icon=icons.PLUS, name="card-new-agent", on_click=model.new_agent
        )
        # As WinUI's Auto column: the launch line's texts give way, not the button's.
        self._new_agent.keep_whole()
        self._folders = CardButton(
            ButtonKind.ACCENT, icon=icons.CHEVRON_DOWN, name="card-new-agent-folders", on_click=model.show_folders_menu
        )
        self._launch = hbox(10, where, hbox(2, self._new_agent, self._folders))
        margins(self._launch, 10, 0, 10, 0)
        self._error = label("", "at-caption", "at-critical", wrap=True)

        # The sections, in a scroll; each a divider on the launch line's side and its content.
        self._subscriptions = SubscriptionsView(theme, model)
        self._sessions_title = label("", "at-body", "at-strong")
        self._sessions_title.set_hexpand(True)
        self._session_count = label("", "at-caption", "at-tertiary", name="card-session-count")
        self._sessions_header = hbox(0, self._sessions_title, self._session_count)
        self._sessions_header.add_css_class("at-section-header")
        self._no_sessions = label("", "at-caption", "at-tertiary", name="card-no-sessions")
        margins(self._no_sessions, 10, 0, 10, 6)
        self._session_rows = vbox(0)
        # Nothing inside a section moves: only its divider goes to the far side.
        self._sessions_content = vbox(0, self._sessions_header, self._no_sessions, self._session_rows)
        self._sessions = _section(self._sessions_content)
        self._recent_title = label("", "at-body", "at-strong")
        self._recent_title.set_hexpand(True)
        self._history = CardButton(ButtonKind.TEXT, icon=icons.HISTORY, name="card-history", on_click=model.open_search)
        self._recent_header = hbox(0, self._recent_title, self._history)
        self._recent_header.add_css_class("at-section-header")
        self._recent_rows = vbox(0)
        self._recent_content = vbox(0, self._recent_header, self._recent_rows)
        self._recent = _section(self._recent_content)
        self._subscription_block = _section(self._subscriptions)
        self._sections = vbox(0)
        self._scroll = Gtk.ScrolledWindow()
        self._scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        self._scroll.set_propagate_natural_height(True)
        self._scroll.set_child(self._sections)
        self._scroll.set_vexpand(True)

        # The footer: the gear for the settings.
        self._gear = CardButton(
            ButtonKind.ICON, icon=icons.SETTINGS, name="card-settings", on_click=model.request_settings
        )
        self._gear.set_halign(Gtk.Align.END)
        gear_row = hbox(0, self._gear)
        gear_row.set_halign(Gtk.Align.END)
        margins(gear_row, 10, 0, 10, 0)
        self._footer_divider = divider()
        self._footer = vbox(0)
        self._footer_row = gear_row

        self._main = vbox(0)
        self._add = self._build_add_form()
        self._content = vbox(0, self._main, self._add)

        for name in ("t",):
            model.watch(name, self._texts)
        model.watch("session_summary", lambda: self._summary.set_label(model.session_summary))
        for name in ("direction", "opens_downward", "title_strip_at_bottom"):
            model.watch(name, self._arrange)
        for name in ("has_agents", "no_agents", "launch_name", "has_launch_name", "default_folder", "folder_pinned",
                     "new_agent_button_tip", "is_launching", "can_start_agent", "launch_note",
                     "has_launch_note"):  # fmt: skip
            model.watch(name, self._launch_line)
        for name in ("error", "has_error"):
            model.watch(name, self._show_error)
        for name in ("sessions", "has_no_sessions", "session_count"):
            model.watch(name, self._rebuild_sessions)
        for name in ("recent", "has_recent"):
            model.watch(name, self._rebuild_recent)
        for name in ("adding", "show_main", "add_error", "has_add_error", "busy"):
            model.watch(name, self._show_panels)
        theme.changed.connect(self._rebuild_sessions)
        self._texts()
        self._arrange()
        self._launch_line()
        self._show_error()
        self._rebuild_sessions()
        self._rebuild_recent()
        self._show_panels()

    def set_tips(self, tips: TipRegistry) -> None:
        self._tips = tips
        self._rebuild_sessions()
        self._subscriptions.set_tips(tips)

    def fit(self, max_height: float) -> None:
        """The tallest the card may be: the scroll's height is what is left under the strip, the launch line, the
        footer and the paddings."""
        others = 0
        for part in (self._strip, self._launch, self._no_agents, self._error, self._footer):
            if part.get_visible():
                _minimum, natural, _, _ = part.measure(Gtk.Orientation.VERTICAL, CARD_WIDTH)
                others += natural
        self._scroll.set_max_content_height(max(_MIN_SCROLL, int(max_height) - others - 32))

    def focus_name(self) -> None:
        self._name.grab_focus()

    # The parts' texts and states.

    def _texts(self) -> None:
        t = self._model.t
        self._app_title.set_label(t.app_title)
        self._no_agents_title.set_label(t.no_agents_title)
        self._no_agents_text.set_label(t.no_agents_text)
        self._open_installations.set_text(t.open_installations)
        self._new_agent.set_text(t.new_agent)
        self._folders.set_tooltip_text(t.new_agent_in)
        self._sessions_title.set_label(t.active_sessions)
        self._no_sessions.set_label(t.no_sessions)
        self._recent_title.set_label(t.recent_sessions)
        self._history.set_text(t.history_button)
        self._history.set_tooltip_text(t.search_sessions)
        self._gear.set_tooltip_text(t.settings)
        self._add_title.set_label(t.add_title)
        self._add_help.set_label(t.add_help)
        self._name_label.set_label(t.add_name)
        self._token_label.set_label(t.add_token)
        self._get_token.set_text(t.add_get_token)
        self._confirm.set_text(t.add_button)
        self._cancel.set_text(t.cancel)
        self._summary.set_label(self._model.session_summary)
        self._rebuild_sessions()
        self._rebuild_recent()

    def _arrange(self) -> None:
        """The order of everything follows the direction the card opens in (ReversibleStacks, the rows' triggers)."""
        down = self._model.opens_downward
        at_bottom = self._model.title_strip_at_bottom
        fill(self._strip, [self._app_title, self._summary, self._mark] if at_bottom else
             [self._mark, self._app_title, self._summary])  # fmt: skip
        margins(self._mark, 10 if at_bottom else 0, 0, 0 if at_bottom else 10, 0)
        margins(self._summary, 10, 0, 0, 0)
        reorder(self._subscription_block, [divider(), self._subscriptions], down)
        reorder(self._sessions, [divider(), self._sessions_content], down)
        reorder(self._recent, [divider(), self._recent_content], down)
        reorder(self._sections, [self._subscription_block, self._sessions, self._recent], down)
        reorder(self._footer, [self._footer_divider, self._footer_row], down)
        launch_parts: list[Gtk.Widget] = [self._no_agents, self._launch]
        margins(self._error, 10, 0 if down else 6, 10, 6 if down else 0)
        reorder(self._main, [*launch_parts, self._error, self._scroll, self._footer], down)
        margins(self._content, 6, 10 if at_bottom else 6, 6, 6 if at_bottom else 10)
        reorder(self._surface, [self._strip, self._content], at_bottom)
        margins(self._strip, 16, 0, 16, 6 if at_bottom else 0)

    def _launch_line(self) -> None:
        model = self._model
        self._no_agents.set_visible(model.no_agents)
        self._launch.set_visible(model.has_agents)
        self._subscription_block.set_visible(model.has_agents)
        self._launch_name.set_label(model.launch_name)
        self._launch_name.set_visible(model.has_launch_name)
        self._pin.set_visible(model.folder_pinned)
        self._default_folder.set_label(model.default_folder)
        self._launch.set_tooltip_text(model.default_folder)
        self._new_agent.set_tooltip_text(model.new_agent_button_tip)
        self._new_agent.set_busy(model.is_launching)
        self._new_agent.set_sensitive(model.can_start_agent)
        self._launch_note.set_label(model.launch_note)
        self._launch_note.set_visible(model.has_launch_note)

    def _show_error(self) -> None:
        self._error.set_label(self._model.error or "")
        self._error.set_visible(self._model.has_error)

    def _rebuild_sessions(self) -> None:
        model = self._model
        self._session_count.set_label(model.session_count)
        self._no_sessions.set_visible(model.has_no_sessions)
        fill(self._session_rows, [session_row(self._theme, item, self._tips) for item in model.sessions])

    def _rebuild_recent(self) -> None:
        model = self._model
        self._recent.set_visible(model.has_recent)
        fill(self._recent_rows, [self._recent_row(item) for item in model.recent])

    def _show_panels(self) -> None:
        model = self._model
        self._main.set_visible(model.show_main)
        self._add.set_visible(model.adding)
        self._add_error.set_label(model.add_error or "")
        self._add_error.set_visible(model.has_add_error)
        self._confirm.set_sensitive(not model.busy)
        if model.adding and self._name.get_text() != model.account_name:
            self._name.set_text(model.account_name)
        if model.adding and self._token.get_text() != model.account_token:
            self._token.set_text(model.account_token)

    def _on_name(self, entry: Gtk.Editable) -> None:
        if self._model.account_name != entry.get_text():
            self._model.account_name = entry.get_text()

    def _on_token(self, entry: Gtk.Editable) -> None:
        if self._model.account_token != entry.get_text():
            self._model.account_token = entry.get_text()

    # The add-subscription form (a claude setup-token token).

    def _build_add_form(self) -> Gtk.Box:
        model = self._model
        self._add_title = label("", "at-subtitle", wrap=True)
        self._add_help = label("", "at-caption", wrap=True)
        margins(self._add_help, top=12)
        self._name_label = label("", "at-body")
        margins(self._name_label, top=16, bottom=4)
        self._name = Gtk.Entry(max_length=NAME_MAX_LENGTH)
        self._name.set_name("card-add-name")
        self._name.add_css_class("at-field")
        self._name.connect("changed", self._on_name)
        self._token_label = label("", "at-body")
        self._token_label.set_hexpand(True)
        self._get_token = CardButton(ButtonKind.TEXT, name="card-add-get-token", on_click=model.get_token)
        token_head = hbox(0, self._token_label, self._get_token)
        margins(token_head, top=12, bottom=4)
        self._token = Gtk.PasswordEntry()
        self._token.set_name("card-add-token")
        self._token.add_css_class("at-field")
        self._token.connect("changed", self._on_token)
        self._add_error = label("", "at-caption", "at-critical", wrap=True, name="card-add-error")
        margins(self._add_error, top=12)
        self._confirm = CardButton(ButtonKind.ACCENT, name="card-add-confirm", on_click=lambda: _confirm(model))
        self._confirm.set_size_request(96, -1)
        self._cancel = CardButton(ButtonKind.STANDARD, name="card-add-cancel", on_click=model.cancel_add)
        self._cancel.set_size_request(96, -1)
        buttons = hbox(8, self._confirm, self._cancel)
        buttons.set_halign(Gtk.Align.END)
        margins(buttons, top=20)
        form = vbox(0, self._add_title, self._add_help, self._name_label, self._name, token_head, self._token,
                    self._add_error, buttons)  # fmt: skip
        margins(form, 10, 0, 10, 0)
        return form


def _confirm(model: CardViewModel) -> None:
    model.confirm_add()
