"""The GTK widget tree as the engine's UiTree (Services/Ui/VisualTree.cs, the reading half of ElementProps.cs).

A window is one of the application's windows, named by its widget name (`card`, `history`, `settings`). A control's
AutomationId is its widget name, set by the view (`widget.set_name("tile:main")`); GTK answers the type's name for a
widget without one, which counts as none. A control is visible when it is visible and its parent shows it (a stack's
other pages, a closed revealer or popover are not); a control taken out of its window is not. Its state comes from
the GTK widget it is (a check button's `isChecked`, a drop-down's `selectedValue` and `options`, an entry's
`placeholder`) and from the view's `ui.automation.tag_state`.
"""

from __future__ import annotations

from collections.abc import Sequence

from gi.repository import Adw, Gtk

from agents_toolkit.testengine.tree import Bounds, NodeFacts, OptionData
from agents_toolkit.ui import automation

type TextField = Gtk.Entry | Gtk.Text | Gtk.SearchEntry | Gtk.PasswordEntry | Gtk.SpinButton
TEXT_FIELDS = (Gtk.Entry, Gtk.Text, Gtk.SearchEntry, Gtk.PasswordEntry, Gtk.SpinButton)
"""GTK's text fields (Gtk.Editable is an interface, so checked through the widgets that have it)."""

WINUI_TYPE_NAMES = {"PasswordEntry": "PasswordBox"}
"""The type names the specs compare, as WinUI's engine reports them (Add machine's password box)."""


def automation_id(widget: Gtk.Widget) -> str | None:
    name = widget.get_name()
    return name if name and name != type(widget).__gtype__.name else None


def page_of(window: Gtk.Window) -> Gtk.Widget | None:
    """What a window shows under its title bar (C#'s Window.Page)."""
    content = window.get_content() if isinstance(window, Adw.Window | Adw.ApplicationWindow) else window.get_child()
    if isinstance(content, Adw.ToolbarView):
        return content.get_content()
    return content


class GtkTree:
    def __init__(self, application: Gtk.Application) -> None:
        self._application = application

    def windows(self) -> Sequence[tuple[str, Gtk.Widget]]:
        return [(automation_id(window) or "window", window) for window in self._application.get_windows()]

    def children(self, node: Gtk.Widget) -> Sequence[Gtk.Widget]:
        children: list[Gtk.Widget] = []
        child = node.get_first_child()
        while child is not None:
            children.append(child)
            child = child.get_next_sibling()
        return children

    def parent(self, node: Gtk.Widget) -> Gtk.Widget | None:
        return None if isinstance(node, Gtk.Window) else node.get_parent()

    def is_window(self, node: Gtk.Widget) -> bool:
        return isinstance(node, Gtk.Window)

    def automation_id(self, node: Gtk.Widget) -> str | None:
        return automation_id(node)

    def visible_self(self, node: Gtk.Widget) -> bool:
        if isinstance(node, Gtk.Window):
            return True
        if node.get_parent() is None:
            return False
        return node.get_visible() and node.get_child_visible()

    def label_text(self, node: Gtk.Widget) -> str | None:
        return node.get_text() or None if isinstance(node, Gtk.Label) else None

    def own_model(self, node: Gtk.Widget) -> object | None:
        return automation.model_of(node)

    def facts(self, node: Gtk.Widget) -> NodeFacts:
        state = {**_state(node), **automation.state_of(node)}
        name = type(node).__name__
        return NodeFacts(
            type_name=WINUI_TYPE_NAMES.get(name, name),
            text=_text(node),
            enabled=node.is_sensitive(),
            bounds=_bounds(node),
            state=state,
            options=_options(node),
            tooltip=node.get_tooltip_text(),
        )


def drop_down_values(drop_down: Gtk.DropDown) -> tuple[list[str], list[str]]:
    """A drop-down's options: their values (the view's `option_keys` where it gives them, else the texts) and texts."""
    texts: list[str] = []
    model = drop_down.get_model()
    if model is not None:
        for index in range(model.get_n_items()):
            item = model.get_item(index)
            texts.append(item.get_string() if isinstance(item, Gtk.StringObject) else str(item))
    keys: object = getattr(drop_down, "option_keys", None)
    if isinstance(keys, tuple) and len(keys) == len(texts) and all(isinstance(key, str) for key in keys):  # pyright: ignore[reportUnknownArgumentType, reportUnknownVariableType]
        return [str(key) for key in keys], texts  # pyright: ignore[reportUnknownVariableType, reportUnknownArgumentType]
    return list(texts), texts


def is_secret(node: Gtk.Widget) -> bool:
    """A password box, or the text widget inside one: the engine reports whether it is empty, never its text."""
    return isinstance(node, Gtk.PasswordEntry) or (
        isinstance(node, Gtk.Text) and isinstance(node.get_parent(), Gtk.PasswordEntry)
    )


def _text(node: Gtk.Widget) -> str | None:
    if is_secret(node):
        return None
    if isinstance(node, Gtk.Label):
        return node.get_text()
    if isinstance(node, TEXT_FIELDS):
        return node.get_text()
    if isinstance(node, Gtk.TextView):
        buffer = node.get_buffer()
        return buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False)
    if isinstance(node, Gtk.CheckButton):
        return node.get_label() or _first_label(node)
    if isinstance(node, Gtk.Button):
        return node.get_label() or _first_label(node)
    if isinstance(node, Gtk.DropDown):
        values, texts = drop_down_values(node)
        index = node.get_selected()
        return texts[index] if 0 <= index < len(values) else None
    return None


def _first_label(node: Gtk.Widget) -> str | None:
    """A composite button's caption: the first label inside it that shows a text."""
    child = node.get_first_child()
    while child is not None:
        if isinstance(child, Gtk.Label) and child.get_visible() and child.get_text():
            return child.get_text()
        found = _first_label(child)
        if found:
            return found
        child = child.get_next_sibling()
    return None


def _bounds(node: Gtk.Widget) -> Bounds | None:
    root = node.get_root()
    if not isinstance(root, Gtk.Widget):
        return None
    ok, rect = node.compute_bounds(root)
    if not ok:
        return None
    return Bounds(rect.get_x(), rect.get_y(), rect.get_width(), rect.get_height())


def _state(node: Gtk.Widget) -> dict[str, object]:
    state: dict[str, object] = {}
    if isinstance(node, Gtk.CheckButton | Gtk.ToggleButton):
        state["isChecked"] = node.get_active()
    elif isinstance(node, Gtk.Switch):
        state["isToggled"] = node.get_active()
    elif isinstance(node, Gtk.DropDown):
        values, _texts = drop_down_values(node)
        index = node.get_selected()
        selected = 0 <= index < len(values)
        state["selectedIndex"] = index if selected else -1
        if selected:
            state["selectedValue"] = values[index]
        state["isOpen"] = _has_open_popover(node)
    elif isinstance(node, Gtk.ListBoxRow):
        state["isSelected"] = node.is_selected()
    elif isinstance(node, Gtk.Expander):
        state["isOpen"] = node.get_expanded()
    elif isinstance(node, Gtk.Range):
        state["value"] = node.get_value()
    if isinstance(node, TEXT_FIELDS):
        placeholder = _placeholder(node)
        if placeholder:
            state["placeholder"] = placeholder
        state["isFocused"] = _has_focus_within(node)
    if isinstance(node, Gtk.PasswordEntry):
        state["isEmpty"] = not node.get_text()
    return state


def _placeholder(node: Gtk.Widget) -> str | None:
    if isinstance(node, Gtk.Entry | Gtk.Text | Gtk.SearchEntry):
        return node.get_placeholder_text()
    if isinstance(node, Gtk.PasswordEntry):
        value: object = node.get_property("placeholder-text")
        return value if isinstance(value, str) else None
    return None


def _has_focus_within(node: Gtk.Widget) -> bool:
    root = node.get_root()
    focus = root.get_focus() if root is not None else None
    return focus is not None and (focus is node or focus.is_ancestor(node))


def _has_open_popover(node: Gtk.Widget) -> bool:
    child = node.get_first_child()
    while child is not None:
        if isinstance(child, Gtk.Popover) and child.get_visible():
            return True
        child = child.get_next_sibling()
    return False


def _options(node: Gtk.Widget) -> tuple[OptionData, ...] | None:
    if not isinstance(node, Gtk.DropDown):
        return None
    values, texts = drop_down_values(node)
    return tuple(OptionData(value, text) for value, text in zip(values, texts, strict=True))
