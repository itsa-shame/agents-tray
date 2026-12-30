"""The Add machine window's content (the Windows client's Components/Machines/AddMachineView.xaml(.cs);
AddMachineViewModel; docs/remote-agents/ui.md, Add machine): the steps across the top (number and name, the current one
strong, the done ones ticked), the step's form in a scrolling area (add_machine_steps.py, add_machine_check.py), its
error worded with its raw detail under it and the busy line of a call on its way, and the buttons at the bottom: Back
on the left; the step's own action and Cancel / Close on the right.

The window (a PanelWindow named `add-machine`), Esc and the session's end when it closes are the controller's: it calls
the view model's closed(), which also empties the password box, then release().
"""

from __future__ import annotations

from gi.repository import GLib, Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import AddMachineStep, AddStepItem
from agents_toolkit.ui.automation import tag_model, tag_state
from agents_toolkit.ui.controls import ButtonKind, Glyph
from agents_toolkit.ui.machines.add_machine_check import CheckStep, InstallStep
from agents_toolkit.ui.machines.add_machine_steps import AccessStep, HostKeyStep, ServerStep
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
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

WINDOW_SIZE = (680, 600)
"""The window's size: the longest step (the server's form) without scrolling (AddMachineView.WindowSize)."""
BUSY_SPINNER_SIZE = 16


def _step_item(item: AddStepItem) -> Gtk.Widget:
    """A step in the header: a tick when done, else its number in a circle (filled while current); its name."""
    if item.is_done:
        mark: Gtk.Widget = Glyph(icons.CHECK)
        mark.add_css_class("at-success")
    else:
        mark = label(item.number, "at-step-number", xalign=0.5)
        mark.set_justify(Gtk.Justification.CENTER)
        if item.is_current:
            mark.add_css_class("at-step-current")
        else:
            mark.add_css_class("at-tertiary")
    name = label(item.name, "at-body")
    if item.is_current:
        name.add_css_class("at-strong")
    if item.is_ahead:
        name.add_css_class("at-tertiary")
    step = hbox(6, mark, name)
    # `add-machine-step:HostKey`: the step's C# name; a test reads whether it is current or done.
    step.set_name("add-machine-step:" + "".join(part.capitalize() for part in item.step.name.split("_")))
    tag_state(step, lambda: {"isCurrent": item.is_current, "isDone": item.is_done})
    return tag_model(step, item)


class AddMachineView(Gtk.Box):
    def __init__(self, theme: Theme, model: AddMachineViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self.model = model
        self._binder = binder.child()
        binder = self._binder
        self._header = hbox(STEP_HEADER_SPACING)
        self._header.set_name("add-machine-steps")
        spaced(self._header, WIZARD_PADDING)
        self._server = ServerStep(model, binder)
        self._check = CheckStep(theme, model, binder)
        self._stack = Gtk.Stack(hhomogeneous=True, vhomogeneous=False)
        for step, page in (
            (AddMachineStep.SERVER, self._server),
            (AddMachineStep.HOST_KEY, HostKeyStep(model, binder)),
            (AddMachineStep.ACCESS, AccessStep(model, binder)),
            (AddMachineStep.CHECK, self._check),
            (AddMachineStep.INSTALL, InstallStep(model, binder)),
        ):
            self._stack.add_named(page, step.name.lower())
        content = vbox(0, self._stack, self._build_error(), self._build_busy())
        scroll = page_scroll(content)
        # Inside the Add subscription window that window's header names the steps.
        self._header.set_visible(model.shows_step_header)
        self.append(self._header)
        self.append(scroll)
        self.append(self._build_footer())
        self._watch()

    def focus_first(self) -> None:
        """The caret in Address, where the window starts."""
        self._server.focus_first()

    def release(self) -> None:
        """Lets go of the view model's watchers (the window closed)."""
        self._check.release()
        self._binder.release()

    def _build_error(self) -> Gtk.Widget:
        """The step's problem worded, its raw detail under it."""
        self._error = wrapped("at-body", "at-critical")
        self._error_detail = mono(wrap=True)
        self._error_box = spaced(vbox(2, self._error, self._error_detail), EDITOR_MARGIN)
        self._error_box.set_name("add-machine-error")
        return self._error_box

    def _build_busy(self) -> Gtk.Widget:
        """A call on its way: a spinner and what it does ("Reading the server's host key…")."""
        self._spinner = Gtk.Spinner()
        self._spinner.set_size_request(BUSY_SPINNER_SIZE, BUSY_SPINNER_SIZE)
        self._busy_text = label("", "at-caption")
        self._busy = spaced(hbox(8, self._spinner, self._busy_text), EDITOR_MARGIN)
        self._busy.set_name("add-machine-busy")
        return self._busy

    def _build_footer(self) -> Gtk.Widget:
        """Back on the left; the step's action, Clean first, Cancel (a run), Retry and Cancel / Close on the right."""
        model = self.model
        self._back = footer_button(ButtonKind.STANDARD, model.go_back, "add-machine-back")
        self._next = footer_button(ButtonKind.ACCENT, model.next, "add-machine-next")
        self._trust = footer_button(ButtonKind.ACCENT, model.trust, "add-machine-trust")
        self._check_button = footer_button(ButtonKind.ACCENT, model.check, "add-machine-check")
        self._clean_first = footer_button(ButtonKind.STANDARD, model.clean_first, "add-machine-clean-first")
        self._set_up = footer_button(ButtonKind.ACCENT, model.set_up, "add-machine-setup")
        self._cancel_run = footer_button(ButtonKind.STANDARD, model.cancel_run, "add-machine-cancel-run")
        self._retry = footer_button(ButtonKind.ACCENT, model.retry, "add-machine-retry")
        self._continue = footer_button(ButtonKind.ACCENT, model.go_on, "add-machine-continue")
        self._close = footer_button(ButtonKind.STANDARD, model.close, "add-machine-close")
        return footer(
            self._back,
            self._next,
            self._trust,
            self._check_button,
            self._clean_first,
            self._set_up,
            self._cancel_run,
            self._retry,
            self._continue,
            self._close,
        )

    def _watch(self) -> None:
        model = self.model
        binder = self._binder
        binder.watch(model, "steps", lambda: fill(self._header, [_step_item(item) for item in model.steps]))
        binder.watch(model, "step", self._show_step)
        binder.watch(model, ("error", "has_error", "error_detail", "has_error_detail"), self._show_error)
        binder.watch(model, ("is_busy", "busy_text"), self._show_busy)
        binder.watch(
            model,
            (
                "t",
                "step",
                "is_busy",
                "can_go_back",
                "host_key_trusted",
                "can_check",
                "can_clean_first",
                "can_set_up",
                "set_up_text",
                "can_retry",
                "can_continue",
                "succeeded",
            ),
            self._show_buttons,
        )
        binder.watch(model.run, ("is_running", "can_cancel"), self._show_buttons)

    def _show_step(self) -> None:
        """The step's page, and the focus on what the step asks for: a selectable text (the fingerprint) left with the
        focus would show itself selected."""
        step = self.model.step
        self._stack.set_visible_child_name(step.name.lower())
        target: Gtk.Widget | None = {
            AddMachineStep.SERVER: self._server.address,
            AddMachineStep.HOST_KEY: self._trust,
            AddMachineStep.ACCESS: self._check_button,
            AddMachineStep.CHECK: self._set_up,
            AddMachineStep.INSTALL: self._close,
        }.get(step)

        def focus() -> bool:
            if target is not None and target.get_mapped() and target.get_sensitive():
                target.grab_focus()
            else:
                self._close.grab_focus()
            return GLib.SOURCE_REMOVE

        GLib.idle_add(focus)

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
        run = model.run
        step = model.step
        self._back.set_text(t.back)
        self._back.set_sensitive(model.can_go_back)
        self._next.set_text(t.next)
        self._next.set_visible(step == AddMachineStep.SERVER)
        self._next.set_sensitive(not model.is_busy)
        self._trust.set_text(t.next if model.host_key_trusted else t.trust_host_key)
        self._trust.set_visible(step == AddMachineStep.HOST_KEY)
        self._trust.set_sensitive(not model.is_busy)
        self._check_button.set_text(t.check_server)
        self._check_button.set_visible(step == AddMachineStep.ACCESS)
        self._check_button.set_sensitive(model.can_check)
        self._clean_first.set_text(t.clean_first)
        self._clean_first.set_visible(step == AddMachineStep.CHECK and model.can_clean_first)
        self._set_up.set_text(model.set_up_text or t.set_up)
        self._set_up.set_visible(step == AddMachineStep.CHECK)
        self._set_up.set_sensitive(model.can_set_up)
        self._cancel_run.set_text(t.cancel)
        self._cancel_run.set_visible(run.is_running)
        self._cancel_run.set_sensitive(run.can_cancel)
        self._retry.set_text(t.retry)
        self._retry.set_visible(model.can_retry)
        # Inside the Add subscription window: Next after the setup goes on to the subscription.
        self._continue.set_text(t.next)
        self._continue.set_visible(model.can_continue)
        # Cancel before the server is set up, Close afterwards; not while the run goes on.
        self._close.set_text(t.close if model.succeeded else t.cancel)
        self._close.set_visible(not run.is_running)
