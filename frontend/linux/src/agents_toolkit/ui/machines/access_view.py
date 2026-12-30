"""The question before an agent starts on a server (docs/server-access/PLAN.md; the Windows client's
Components/Machines/ServerAccessView.xaml; ServerAccessViewModel): what of this computer's the server may have for this
launch, a box each, the last answer ticked; then Start and Cancel. The window and what its close means are the
controller's."""

from __future__ import annotations

from collections.abc import Sequence

from gi.repository import Gtk

from agents_toolkit.presentation.machines.server_access_view_model import AccessChoice, ServerAccessViewModel
from agents_toolkit.ui.controls import ButtonKind
from agents_toolkit.ui.folders.review_view import detailed_button
from agents_toolkit.ui.machines.form import footer, footer_button, page_scroll, wrapped
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Check
from agents_toolkit.ui.settings.layout import SECTION_MARGIN, spaced
from agents_toolkit.ui.widgets import label, vbox

ACCESS_WINDOW_SIZE = (520, 560)
"""The question's window: about eight choices in sight (ServerAccessView.WindowSize)."""
ACCESS_SPACING = 6


class ServerAccessView(Gtk.Box):
    def __init__(self, model: ServerAccessViewModel) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        t = model.t
        intro = wrapped("at-body", name="access-intro")
        intro.set_label(model.intro)
        shared = wrapped("at-body", "at-caution", name="access-shared")
        shared.set_label(t.access_shared)
        content = vbox(
            ACCESS_SPACING,
            intro,
            shared,
            *self._section(t.access_servers_field, model.servers),
            *self._section(t.access_other_field, model.others),
        )
        self._confirm = footer_button(ButtonKind.ACCENT, model.confirm, "access-confirm")
        self._confirm.set_text(t.access_confirm)
        cancel = footer_button(ButtonKind.STANDARD, model.cancel, "access-cancel")
        cancel.set_text(t.cancel)
        self.append(page_scroll(content))
        self.append(footer(None, self._confirm, cancel))

    def focus_first(self) -> None:
        self._confirm.grab_focus()

    @staticmethod
    def _section(title: str, choices: Sequence[AccessChoice]) -> tuple[Gtk.Widget, ...]:
        """A heading over its choices; nothing without any."""
        if not choices:
            return ()
        rows: list[Gtk.Widget] = [spaced(label(title, "at-body", "at-strong"), SECTION_MARGIN)]
        for choice in choices:
            button = detailed_button(choice.name, choice.text, choice.detail)
            Check(button, lambda choice=choice: choice.is_checked, choice.toggle)
            rows.append(button)
        return tuple(rows)
