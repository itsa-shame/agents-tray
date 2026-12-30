"""The last two steps of the Add machine window (the Windows client's Components/Machines/AddMachineView.xaml, its check
and install parts; AddMachineViewModel): what the probe found, a refusal worded with its raw detail, a server part there
already (decision 20) and, once Clean first was chosen, the clean in place; then the setup's run: "this takes a few
minutes" while it runs, else the result above the steps (U21), then the steps with their output.
"""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.machines.add_machine_view_model import AddMachineViewModel
from agents_toolkit.presentation.machines.models import ProbeFinding
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.machines.clean_view import CleanView
from agents_toolkit.ui.machines.form import FORM_ROW_MARGIN, field_label, form_grid, mono, wrapped
from agents_toolkit.ui.machines.run_steps import RunStepsView
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import spaced
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, vbox

STEP_SPACING = 8


def _finding(item: ProbeFinding) -> Gtk.Widget:
    """A line of the findings: what (System:) and what was found."""
    grid = form_grid()
    caption = field_label(top=True)
    caption.set_margin_top(0)
    caption.set_label(item.label)
    value = wrapped("at-body", expand=True)
    value.set_label(item.value)
    grid.attach(caption, 0, 0, 1, 1)
    grid.attach(value, 1, 0, 1, 1)
    return tag_model(spaced(grid, FORM_ROW_MARGIN), item)


class CheckStep(Gtk.Box):
    """The probe's findings, a refusal, decision 20's box and the clean of a part there already."""

    def __init__(self, theme: Theme, model: AddMachineViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=STEP_SPACING)
        self._theme = theme
        self._model = model
        self._binder = binder
        self._findings = vbox(0)
        self._findings.set_name("add-machine-findings")
        self._refused = wrapped("at-body", "at-strong", "at-critical")
        self._refusal_text = wrapped("at-body")
        self._refusal_detail = mono(wrap=True)
        self._refusal = vbox(0, self._refused, self._refusal_text, self._refusal_detail)
        self._refusal.set_name("add-machine-refusal")
        self._existing_title = wrapped("at-body", "at-strong")
        self._existing_text = wrapped("at-body")
        self._existing = vbox(4, self._existing_title, self._existing_text)
        self._existing.add_css_class("at-note-box")
        self._existing.set_name("add-machine-existing")
        self._clean_host = vbox(0)
        self._clean: CleanView | None = None
        for child in (self._findings, self._refusal, self._existing, self._clean_host):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "findings", lambda: fill(self._findings, [_finding(item) for item in model.findings]))
        binder.watch(model, ("refusal_text", "refusal_detail", "has_refusal"), self._show_refusal)
        binder.watch(model, ("existing_text", "has_existing"), self._show_existing)
        binder.watch(model, "clean", self._show_clean)

    def release(self) -> None:
        """The clean in place lets go of its view model (the window closed)."""
        if self._clean is not None:
            self._clean.release()

    def _texts(self) -> None:
        t = self._model.t
        self._refused.set_label(t.check_refused)
        self._existing_title.set_label(t.existing_title)

    def _show_refusal(self) -> None:
        model = self._model
        self._refusal.set_visible(model.has_refusal)
        self._refusal_text.set_label(model.refusal_text)
        self._refusal_detail.set_label(model.refusal_detail)
        self._refusal_detail.set_visible(bool(model.refusal_detail))

    def _show_existing(self) -> None:
        self._existing.set_visible(self._model.has_existing)
        self._existing_text.set_label(self._model.existing_text)

    def _show_clean(self) -> None:
        """Clean first: the clean's view made when the clean is chosen, dropped with it."""
        clean = self._model.clean
        if self._clean is not None and (clean is None or clean is not self._clean.model):
            self._clean.release()
            self._clean = None
        if clean is not None and self._clean is None:
            self._clean = CleanView(self._theme, clean, self._binder)
        fill(self._clean_host, [self._clean] if self._clean is not None else [])


class InstallStep(Gtk.Box):
    """The setup's run: the wait's note or the result, then the steps and their output."""

    def __init__(self, model: AddMachineViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=STEP_SPACING)
        self._model = model
        self._minutes = wrapped("at-body")
        # Above the steps: the output under them can push the end of the page out of sight.
        self._done = wrapped("at-body", "at-strong", "at-success", name="add-machine-done")
        for child in (self._minutes, self._done, RunStepsView(binder, model.run, fills_height=True)):
            self.append(child)
        binder.watch(model, "t", lambda: self._minutes.set_label(model.t.run_takes_minutes))
        binder.watch(model.run, "is_running", lambda: self._minutes.set_visible(model.run.is_running))
        binder.watch(model, ("succeeded", "done_text"), self._show_done)

    def _show_done(self) -> None:
        self._done.set_label(self._model.done_text)
        self._done.set_visible(self._model.succeeded)
