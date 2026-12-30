"""The Add subscription window's content (the Windows client's Components/Subscriptions/AddSubscriptionView.xaml(.cs);
AddSubscriptionViewModel; docs/remote-agents/ui.md, Add subscription): the path's steps across the top, then either
the window's own page (the machine, the agent's install, the subscription) in a scrolling area with its error, its wait
and the buttons at the bottom (Back on the left; the step's action and Cancel / Close on the right), or a new server's
steps: Add machine's own view, embedded, its header left to this one.

The window (a PanelWindow named `add-subscription`), Esc and what closing ends are the controller's: it calls the view
model's closed(), which also ends a new server's setup session, then release().
"""

from __future__ import annotations

from gi.repository import GLib, Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.subscriptions.models import WizardStepItem
from agents_toolkit.presentation.subscriptions.view_model import AddSubscriptionViewModel
from agents_toolkit.ui.automation import tag_model, tag_state
from agents_toolkit.ui.controls import ButtonKind, Glyph
from agents_toolkit.ui.machines.add_machine_view import AddMachineView
from agents_toolkit.ui.machines.form import (
    STEP_HEADER_SPACING,
    WIZARD_PADDING,
    footer,
    footer_button,
    mono,
    page_scroll,
    wrapped,
)
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, spaced
from agents_toolkit.ui.subscriptions.forms import InstallPage, MachinePage, SubscriptionPage
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

WINDOW_SIZE = (680, 600)
"""Add machine's size: a new server's steps run in this window (AddSubscriptionView.WindowSize)."""
_BUSY_SPINNER_SIZE = 16


def _step_item(item: WizardStepItem) -> Gtk.Widget:
    """A step in the header: a tick when done, else its number in a circle (filled while current); its name."""
    if item.is_done:
        mark: Gtk.Widget = Glyph(icons.CHECK)
        mark.add_css_class("at-success")
    else:
        mark = label(item.number, "at-step-number", xalign=0.5)
        mark.set_justify(Gtk.Justification.CENTER)
        mark.add_css_class("at-step-current" if item.is_current else "at-tertiary")
    name = label(item.name, "at-body")
    if item.is_current:
        name.add_css_class("at-strong")
    if item.is_ahead:
        name.add_css_class("at-tertiary")
    step = hbox(6, mark, name)
    step.set_name(item.id)
    tag_state(step, lambda: {"isCurrent": item.is_current, "isDone": item.is_done})
    return tag_model(step, item)


class AddSubscriptionView(Gtk.Box):
    def __init__(self, theme: Theme, model: AddSubscriptionViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self.model = model
        self._theme = theme
        self._binder = binder.child()
        binder = self._binder
        self._server_view: AddMachineView | None = None
        self._server_binder = binder.child()
        self._header = hbox(STEP_HEADER_SPACING)
        self._header.set_name("add-subscription-steps")
        spaced(self._header, WIZARD_PADDING)
        self._machine = MachinePage(model, binder)
        self._install = InstallPage(model, binder)
        self._subscription = SubscriptionPage(model, binder)
        self._pages = Gtk.Stack(hhomogeneous=True, vhomogeneous=False)
        self._pages.add_named(self._machine, "machine")
        self._pages.add_named(self._install, "agent")
        self._pages.add_named(self._subscription, "subscription")
        own = vbox(0, page_scroll(vbox(0, self._pages, self._build_error(), self._build_busy())), self._build_footer())
        self._server_host = vbox(0)
        self._server_host.set_vexpand(True)
        self._outer = Gtk.Stack(hhomogeneous=True, vhomogeneous=False, vexpand=True)
        self._outer.add_named(own, "own")
        self._outer.add_named(self._server_host, "server")
        self.append(self._header)
        self.append(self._outer)
        self._watch()

    def focus_first(self) -> None:
        """The focus on the machine step's Next, where the window starts."""
        GLib.idle_add(self._focus_next)

    def release(self) -> None:
        """Lets go of the view model's watchers (the window closed)."""
        if self._server_view is not None:
            self._server_view.release()
        self._binder.release()

    def _build_error(self) -> Gtk.Widget:
        """The step's problem worded, its raw detail under it."""
        self._error = wrapped("at-body", "at-critical")
        self._error_detail = mono(wrap=True)
        self._error_box = spaced(vbox(2, self._error, self._error_detail), EDITOR_MARGIN)
        self._error_box.set_name("add-subscription-error")
        return self._error_box

    def _build_busy(self) -> Gtk.Widget:
        """A wait or a call on its way: a spinner and what it waits for ("Waiting for the sign-in in the terminal…")."""
        self._spinner = Gtk.Spinner()
        self._spinner.set_size_request(_BUSY_SPINNER_SIZE, _BUSY_SPINNER_SIZE)
        self._busy_text = label("", "at-caption")
        self._busy = spaced(hbox(8, self._spinner, self._busy_text), EDITOR_MARGIN)
        self._busy.set_name("add-subscription-busy")
        return self._busy

    def _build_footer(self) -> Gtk.Widget:
        """Back on the left; Next, Install…, Add, Sign in and Cancel / Close on the right."""
        model = self.model
        self._back = footer_button(ButtonKind.STANDARD, model.go_back, "add-subscription-back")
        self._next = footer_button(ButtonKind.ACCENT, model.next, "add-subscription-next")
        self._install_button = footer_button(ButtonKind.ACCENT, model.install, "add-subscription-install")
        self._add = footer_button(ButtonKind.ACCENT, model.add, "add-subscription-add")
        self._sign_in = footer_button(ButtonKind.ACCENT, model.sign_in, "add-subscription-sign-in")
        self._close = footer_button(ButtonKind.STANDARD, model.close, "add-subscription-close")
        return footer(self._back, self._next, self._install_button, self._add, self._sign_in, self._close)

    def _watch(self) -> None:
        model = self.model
        binder = self._binder
        binder.watch(model, "steps", lambda: fill(self._header, [_step_item(item) for item in model.steps]))
        pages = ("is_machine_step", "is_agent_step", "is_subscription_step", "show_own_page")
        binder.watch(model, pages, self._show_page)
        binder.watch(model, "server", self._show_server)
        binder.watch(model, ("error", "has_error", "error_detail", "has_error_detail"), self._show_error)
        binder.watch(model, ("is_busy", "busy_text"), self._show_busy)
        buttons = ("t", "can_go_back", "can_next", "can_install", "can_add", "can_sign_in", "close_text", "add_text")
        binder.watch(model, (*buttons, "show_add_button", "show_sign_in", *pages), self._show_buttons)

    def _show_page(self) -> None:
        model = self.model
        self._outer.set_visible_child_name("own" if model.show_own_page else "server")
        if model.is_agent_step:
            self._pages.set_visible_child_name("agent")
        elif model.is_subscription_step:
            self._pages.set_visible_child_name("subscription")
            GLib.idle_add(self._focus_form)
        else:
            self._pages.set_visible_child_name("machine")

    def _show_server(self) -> None:
        """A new server's steps: Add machine's view for its view model (its password box with it), or none."""
        if self._server_view is not None:
            self._server_view.release()
            self._server_view = None
        server = self.model.server
        views = [] if server is None else [AddMachineView(self._theme, server, self._server_binder)]
        fill(self._server_host, views)
        if views:
            self._server_view = views[0]
            views[0].set_vexpand(True)
            views[0].focus_first()

    def _show_error(self) -> None:
        model = self.model
        self._error_box.set_visible(model.has_error)
        self._error.set_label(model.error or "")
        self._error_detail.set_label(model.error_detail)
        self._error_detail.set_visible(model.has_error_detail)

    def _show_busy(self) -> None:
        busy = self.model.is_busy
        self._busy.set_visible(busy)
        self._spinner.set_spinning(busy)
        self._busy_text.set_label(self.model.busy_text)

    def _show_buttons(self) -> None:
        model = self.model
        t = model.t
        self._back.set_text(t.back)
        self._back.set_sensitive(model.can_go_back)
        self._next.set_text(t.next)
        self._next.set_visible(model.is_machine_step)
        self._next.set_sensitive(model.can_next)
        self._install_button.set_text(t.install_button)
        self._install_button.set_visible(model.is_agent_step)
        self._install_button.set_sensitive(model.can_install)
        self._add.set_text(model.add_text)
        self._add.set_visible(model.is_subscription_step and model.show_add_button)
        self._add.set_sensitive(model.can_add)
        self._sign_in.set_text(t.sign_in)
        self._sign_in.set_visible(model.is_subscription_step and model.show_sign_in)
        self._sign_in.set_sensitive(model.can_sign_in)
        self._close.set_text(model.close_text)

    def _focus_next(self) -> bool:
        if self._next.get_mapped() and self._next.get_sensitive():
            self._next.grab_focus()
        return GLib.SOURCE_REMOVE

    def _focus_form(self) -> bool:
        self._subscription.focus_first()
        return GLib.SOURCE_REMOVE
