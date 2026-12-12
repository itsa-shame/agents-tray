"""A setup's, an update's or a clean's run (the Windows client's Components/Machines/RunStepsView.xaml; RunViewModel):
the steps in a hairline box, each with its mark (a spinner while it runs, a tick when done, a dash when skipped or not
available here, a warning when it failed, an open circle while it waits) and a note; under it the output of the running
(else the failed) step, shown on demand in a fixed-height monospace box that keeps its end in sight; then, after a
failure, the reason worded with what to do and its raw detail.
"""

from __future__ import annotations

from gi.repository import GLib, Gtk, Pango

from agents_tray.design import icons
from agents_tray.presentation.machines.models import RunStepRow
from agents_tray.presentation.machines.run_view_model import RunViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton, Glyph
from agents_tray.ui.machines.form import unselect_on_blur
from agents_tray.ui.machines.style import install_styles
from agents_tray.ui.settings.controls import Binder
from agents_tray.ui.settings.layout import EDITOR_MARGIN, spaced, table
from agents_tray.ui.widgets import fill, hbox, label, margins, vbox

RUN_MARK_SIZE = 16
RUN_STEP_SPACING = 10
RUN_STEP_PADDING = (10, 4, 10, 4)
RUN_STEPS_PADDING = 4
OUTPUT_HEIGHT = 160


def _mark(item: RunStepRow) -> Gtk.Widget:
    """The step's state as a mark in a fixed column."""
    if item.is_running:
        spinner = Gtk.Spinner(spinning=True)
        spinner.set_size_request(RUN_MARK_SIZE, RUN_MARK_SIZE)
        return spinner
    if item.is_done:
        glyph = Glyph(icons.CHECK)
        glyph.add_css_class("at-success")
    elif item.is_failed:
        glyph = Glyph(icons.WARNING)
        glyph.add_css_class("at-critical")
    elif item.is_passed:
        glyph = Glyph(icons.MINUS)
        glyph.add_css_class("at-tertiary")
    else:
        glyph = Glyph(icons.PENDING)
        glyph.add_css_class("at-tertiary")
    return glyph


def step_row(item: RunStepRow) -> Gtk.Widget:
    """A step (`run-step:<key>`): its mark, its name (strong while current, faint while waiting), its note."""
    mark = Gtk.Box()
    mark.set_size_request(RUN_MARK_SIZE, RUN_MARK_SIZE)
    mark.set_valign(Gtk.Align.CENTER)
    mark.append(_mark(item))
    name = label(item.name, "at-body", *(("at-strong",) if item.is_current else ()))
    name.set_hexpand(True)
    if item.is_waiting:
        name.add_css_class("at-tertiary")
    line = hbox(RUN_STEP_SPACING, mark, name)
    if item.has_note:
        note = label(item.note, "at-caption", "at-tertiary")
        note.set_valign(Gtk.Align.CENTER)
        line.append(note)
    margins(line, *RUN_STEP_PADDING)
    line.set_name(f"run-step:{item.key}")
    return tag_model(line, item)


class RunStepsView(Gtk.Box):
    """The run's steps, its output (Show / Hide output) and its failure; `run` may be replaced (show_run)."""

    def __init__(self, binder: Binder, run: RunViewModel) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self._binder = binder.child()
        self._run = run
        self._rows = vbox(0)
        margins(self._rows, *(RUN_STEPS_PADDING,) * 4)
        steps = table(self._rows)
        steps.set_name("run-steps")
        self._toggle = CardButton(ButtonKind.TEXT, name="run-output-toggle", on_click=self._toggle_output)
        self._toggle.set_halign(Gtk.Align.START)
        margins(self._toggle, top=4)
        self._output = Gtk.Label(xalign=0.0, yalign=0.0, selectable=True)
        self._output.add_css_class("at-mono")
        self._output.set_name("run-output")
        unselect_on_blur(self._output)
        self._output.set_wrap(False)
        margins(self._output, 8, 6, 8, 6)
        self._scroll = Gtk.ScrolledWindow()
        self._scroll.set_policy(Gtk.PolicyType.AUTOMATIC, Gtk.PolicyType.AUTOMATIC)
        self._scroll.set_child(self._output)
        self._scroll.set_min_content_height(OUTPUT_HEIGHT)
        self._scroll.set_max_content_height(OUTPUT_HEIGHT)
        self._scroll.add_css_class("at-output")
        self._failure_title = label("", "at-body", "at-strong", "at-critical", wrap=True)
        self._failure_text = label("", "at-body", wrap=True)
        self._failure_detail = Gtk.Label(xalign=0.0, selectable=True, wrap=True)
        self._failure_detail.set_wrap_mode(Pango.WrapMode.WORD_CHAR)
        self._failure_detail.add_css_class("at-mono")
        unselect_on_blur(self._failure_detail)
        spaced(self._failure_detail, EDITOR_MARGIN)
        self._failure = spaced(vbox(2, self._failure_title, self._failure_text, self._failure_detail), EDITOR_MARGIN)
        self._failure.set_name("run-failure")
        for child in (steps, self._toggle, self._scroll, self._failure):
            self.append(child)
        self._watch()

    def show_run(self, run: RunViewModel) -> None:
        """Another run (a new clean or setup in the same window)."""
        if run is self._run:
            return
        self._run = run
        self._binder.release()
        self._watch()

    def _watch(self) -> None:
        run = self._run
        binder = self._binder
        binder.watch(run, "rows", lambda: fill(self._rows, [step_row(item) for item in run.rows]))
        binder.watch(run, ("has_output", "output_shown", "output_toggle_text"), self._show_output_box)
        binder.watch(run, "output", self._show_output)
        binder.watch(
            run, ("failure_title", "has_failure", "failure_text", "failure_detail", "has_failure_detail"), self._fail
        )

    def _toggle_output(self) -> None:
        self._run.toggle_output()

    def _show_output_box(self) -> None:
        run = self._run
        self._toggle.set_text(run.output_toggle_text)
        self._toggle.set_visible(run.has_output)
        self._scroll.set_visible(run.output_shown and run.has_output)

    def _show_output(self) -> None:
        self._output.set_label(self._run.output)

        def to_end() -> bool:
            # New output keeps its last line in sight, as a terminal does.
            adjustment = self._scroll.get_vadjustment()
            adjustment.set_value(adjustment.get_upper() - adjustment.get_page_size())
            return GLib.SOURCE_REMOVE

        GLib.idle_add(to_end)

    def _fail(self) -> None:
        run = self._run
        self._failure.set_visible(run.has_failure)
        self._failure_title.set_label(run.failure_title or "")
        self._failure_text.set_label(run.failure_text)
        self._failure_text.set_visible(bool(run.failure_text))
        self._failure_detail.set_label(run.failure_detail)
        self._failure_detail.set_visible(run.has_failure_detail)
