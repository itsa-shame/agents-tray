"""What a new subscription's folder form has besides the master's items: Connect to common memory (this computer's)
and Connect to shared toolkit (while the toolkit is on); the Add subscription window's (`add-subscription`)."""

from __future__ import annotations

from agents_toolkit.presentation.settings.editors import AddFolderEditor
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.ui.settings.controls import Binder, Check, check_button
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, spaced
from agents_toolkit.ui.widgets import vbox


class FolderExtras:
    """The two switches of a new subscription's folder, under its items."""

    def __init__(self, editor: AddFolderEditor, binder: Binder, prefix: str) -> None:
        self._editor = editor
        self._memory = spaced(check_button(f"{prefix}-memory"), EDITOR_MARGIN)
        self._memory_check = Check(self._memory, lambda: editor.connect_memory, editor.toggle_memory)
        self._toolkit = spaced(check_button(f"{prefix}-toolkit"), EDITOR_MARGIN)
        self._toolkit_check = Check(self._toolkit, lambda: editor.connect_toolkit, editor.toggle_toolkit)
        self.widget = vbox(0, self._memory, self._toolkit)
        binder.watch(editor, ("show_memory", "connect_memory"), self._show_memory)
        binder.watch(editor, ("show_toolkit", "connect_toolkit"), self._show_toolkit)

    def set_texts(self, t: Texts) -> None:
        self._memory.set_label(t.memory_connect)
        self._toolkit.set_label(t.toolkit_connect)

    def _show_memory(self) -> None:
        self._memory.set_visible(self._editor.show_memory)
        self._memory_check.refresh()

    def _show_toolkit(self) -> None:
        self._toolkit.set_visible(self._editor.show_toolkit)
        self._toolkit_check.refresh()
