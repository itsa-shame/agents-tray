"""The engine's actions on GTK widgets (Services/Ui/Taps.cs, Hovers.cs, Inputs.cs, Selects.cs, ElementCapture).

A click goes the way the control takes one: a button's `clicked`, a check button's, switch's or drop-down's
activation, a text field's focus; any other control through its own click gestures — the view's `widgets.on_click`,
whose `released` handler runs as for a real click — or, for a composite control, those of the first part inside it
without an id of its own (a part with an id is another control). GTK's own widgets keep their gestures to themselves.
Hovering raises the `enter` / `leave` of the motion controllers of the nearest control at or above the target that has
one (`widgets.on_hover`: a session row shows its buttons). A screenshot renders the control through a WidgetPaintable
with its window's renderer.
"""

from __future__ import annotations

import asyncio
from collections.abc import Callable, Sequence
from pathlib import Path

from gi.repository import GLib, Gtk

from agents_tray.testengine.driver import SelectOutcome
from agents_tray.testengine.errors import EngineError, RpcErrorCode
from agents_tray.testengine.gtk.tree import TEXT_FIELDS, GtkTree, automation_id, drop_down_values, page_of
from agents_tray.testengine.tree import path_of
from agents_tray.ui import automation

_PRIMARY = 1
_SECONDARY = 3
_BUILT_IN = (Gtk.Button, Gtk.CheckButton, Gtk.Switch, *TEXT_FIELDS, Gtk.DropDown, Gtk.Range)
"""GTK's own controls: their gestures and their parts are GTK's, never the target of an engine click."""


class GtkDriver:
    def __init__(self, tree: GtkTree) -> None:
        self._tree = tree

    @property
    def tree(self) -> GtkTree:
        return self._tree

    def window_infos(self) -> Sequence[dict[str, object]]:
        infos: list[dict[str, object]] = []
        for name, window in self._tree.windows():
            if not isinstance(window, Gtk.Window):
                continue
            page = page_of(window)
            default_width, default_height = window.get_default_size()
            infos.append(
                {
                    "name": name,
                    "title": window.get_title(),
                    "page": type(page).__name__ if page is not None else None,
                    "width": window.get_width() or default_width,
                    "height": window.get_height() or default_height,
                }
            )
        return infos

    async def next_turn(self) -> None:
        done: asyncio.Future[None] = asyncio.get_running_loop().create_future()

        def idle() -> bool:
            if not done.done():
                done.set_result(None)
            return GLib.SOURCE_REMOVE

        GLib.idle_add(idle)
        await done

    def tap(self, node: Gtk.Widget, button: str, taps: int) -> None:
        number = _SECONDARY if button == "secondary" else _PRIMARY
        action = _find_tap(node, number, taps)
        if action is None:
            raise EngineError(
                RpcErrorCode.NOT_ACTIONABLE,
                f"{path_of(self._tree, node)} ({type(node).__name__}) takes no {_describe(number, taps)}.",
            )
        action()

    def hover(self, node: Gtk.Widget, leave: bool) -> None:
        current: Gtk.Widget | None = node
        while current is not None and not isinstance(current, Gtk.Window):
            motions = _motions(current)
            if motions:
                for motion in motions:
                    if leave:
                        motion.emit("leave")
                    else:
                        motion.emit("enter", current.get_width() / 2, current.get_height() / 2)
                if leave:
                    current.unset_state_flags(Gtk.StateFlags.PRELIGHT)
                else:
                    current.set_state_flags(Gtk.StateFlags.PRELIGHT, False)
                return
            current = current.get_parent()
        raise EngineError(
            RpcErrorCode.NOT_ACTIONABLE,
            f"Cannot hover {path_of(self._tree, node)}: neither it nor a parent reacts to the pointer.",
        )

    def fill(self, node: Gtk.Widget, text: str, submit: bool) -> None:
        if not isinstance(node, TEXT_FIELDS):
            raise EngineError(
                RpcErrorCode.NOT_ACTIONABLE, f"{path_of(self._tree, node)} ({type(node).__name__}) is not a text field."
            )
        if not node.get_editable():
            raise EngineError(RpcErrorCode.NOT_ACTIONABLE, f"{path_of(self._tree, node)} is read-only.")
        node.grab_focus()
        node.set_text(text)
        if submit:
            node.activate()

    def toggle(self, node: Gtk.Widget, value: bool | None) -> bool:
        if isinstance(node, Gtk.Switch | Gtk.CheckButton | Gtk.ToggleButton):
            current = node.get_active()
            wanted = (not current) if value is None else value
            if wanted == current:
                return False
            node.set_active(wanted)
            return True
        checked = automation.state_of(node).get("isChecked")
        if not isinstance(checked, bool):
            raise EngineError(
                RpcErrorCode.NOT_ACTIONABLE,
                f"{path_of(self._tree, node)} ({type(node).__name__}) has no on/off state.",
            )
        if ((not checked) if value is None else value) == checked:
            return False
        # The app's own check rows show their state one way and change it through their click.
        self.tap(node, "primary", 1)
        return True

    def select(self, node: Gtk.Widget, value: str) -> SelectOutcome:
        if not isinstance(node, Gtk.DropDown):
            raise EngineError(
                RpcErrorCode.NOT_ACTIONABLE, f"{path_of(self._tree, node)} ({type(node).__name__}) has no options."
            )
        values, texts = drop_down_values(node)
        if value not in values:
            listed = ", ".join(f"{option} ({text})" for option, text in zip(values, texts, strict=True))
            raise EngineError(RpcErrorCode.NOT_FOUND, f"{path_of(self._tree, node)} has no option '{value}': {listed}.")
        choose: object = getattr(node, "choose_key", None)
        if not (callable(choose) and choose(value)):
            node.set_selected(values.index(value))
        return SelectOutcome.LISTED

    def window_content(self, name: str) -> Gtk.Widget:
        window = next((node for window_name, node in self._tree.windows() if window_name == name), None)
        if not isinstance(window, Gtk.Window):
            raise EngineError(RpcErrorCode.NOT_FOUND, f"No window '{name}'.")
        page = page_of(window)
        if page is None:
            raise EngineError(RpcErrorCode.WRONG_STATE, f"The window '{name}' has no page.")
        return page

    async def capture(self, node: Gtk.Widget, path: Path) -> Path:
        await self.next_turn()
        width, height = node.get_width(), node.get_height()
        if not node.get_mapped() or width <= 0 or height <= 0:
            raise EngineError(RpcErrorCode.WRONG_STATE, f"{path_of(self._tree, node) or 'The window'} is not shown.")
        paintable = Gtk.WidgetPaintable.new(node)
        snapshot = Gtk.Snapshot.new()
        paintable.snapshot(snapshot, width, height)
        render_node = snapshot.to_node()
        native = node.get_native()
        renderer = native.get_renderer() if native is not None else None
        if render_node is None or renderer is None:
            raise EngineError(RpcErrorCode.WRONG_STATE, f"{path_of(self._tree, node)} drew nothing to capture.")
        texture = renderer.render_texture(render_node, None)
        path.parent.mkdir(parents=True, exist_ok=True)
        if not texture.save_to_png(str(path)):
            raise EngineError(RpcErrorCode.INTERNAL_ERROR, f"Could not write {path}.")
        return path


def _find_tap(node: Gtk.Widget, button: int, taps: int) -> Callable[[], None] | None:
    """The click the node takes: its own, else that of the first part inside it without an id of its own."""
    own = _tap_of(node, button, taps)
    if own is not None or isinstance(node, _BUILT_IN):
        return own
    stack = list(reversed(_children(node)))
    while stack:
        current = stack.pop()
        if automation_id(current) is not None:
            continue
        found = _tap_of(current, button, taps)
        if found is not None:
            return found
        if not isinstance(current, _BUILT_IN):
            stack.extend(reversed(_children(current)))
    return None


def _tap_of(node: Gtk.Widget, button: int, taps: int) -> Callable[[], None] | None:
    if button == _PRIMARY:
        activation = _activation(node)
        if activation is not None:
            return lambda: _repeat(activation, taps)
    if isinstance(node, _BUILT_IN):
        return None
    gestures = _clicks(node, button)
    if gestures:
        x, y = node.get_width() / 2, node.get_height() / 2

        def release() -> None:
            for press in range(1, taps + 1):
                for gesture in gestures:
                    gesture.emit("released", press, x, y)

        return release
    if isinstance(node, Gtk.ListBoxRow) and button == _PRIMARY:
        row = node
        return lambda: _activate_row(row)
    return None


def _activation(node: Gtk.Widget) -> Callable[[], None] | None:
    if isinstance(node, Gtk.Button):
        button = node
        return lambda: button.emit("clicked")
    if isinstance(node, Gtk.CheckButton | Gtk.Switch | Gtk.DropDown):
        control = node
        return lambda: _activate(control)
    if isinstance(node, TEXT_FIELDS):
        editable = node
        return lambda: _focus(editable)
    return None


def _activate(widget: Gtk.Widget) -> None:
    widget.activate()


def _focus(widget: Gtk.Widget) -> None:
    widget.grab_focus()


def _activate_row(row: Gtk.ListBoxRow) -> None:
    box = row.get_parent()
    if isinstance(box, Gtk.ListBox) and row.get_selectable():
        box.select_row(row)
    row.activate()


def _repeat(action: Callable[[], None], times: int) -> None:
    for _ in range(times):
        action()


def _controllers(node: Gtk.Widget) -> list[Gtk.EventController]:
    model = node.observe_controllers()
    found: list[Gtk.EventController] = []
    for index in range(model.get_n_items()):
        item = model.get_item(index)
        if isinstance(item, Gtk.EventController):
            found.append(item)
    return found


def _clicks(node: Gtk.Widget, button: int) -> list[Gtk.GestureClick]:
    """The node's click gestures for `button` (0: any button)."""
    return [
        controller
        for controller in _controllers(node)
        if isinstance(controller, Gtk.GestureClick) and controller.get_button() in (0, button)
    ]


def _motions(node: Gtk.Widget) -> list[Gtk.EventControllerMotion]:
    """The node's own hover controllers (a page's capture-phase pointer tracking is not one)."""
    return [
        controller
        for controller in _controllers(node)
        if isinstance(controller, Gtk.EventControllerMotion)
        and controller.get_propagation_phase() != Gtk.PropagationPhase.CAPTURE
    ]


def _children(node: Gtk.Widget) -> list[Gtk.Widget]:
    children: list[Gtk.Widget] = []
    child = node.get_first_child()
    while child is not None:
        children.append(child)
        child = child.get_next_sibling()
    return children


def _describe(button: int, taps: int) -> str:
    kind = "secondary click" if button == _SECONDARY else "click"
    return kind if taps == 1 else f"{taps}-tap {kind}"
