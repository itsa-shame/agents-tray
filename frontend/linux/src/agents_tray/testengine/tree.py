"""The widget tree as the engine sees it (Services/Ui/VisualTree.cs), behind a port so the locator rules, the
properties and the waits are plain Python: `gtk/tree.py` implements `UiTree` over GTK widgets, the tests over fakes.

A node is a window or a control. A control is shown when it and every ancestor below its window are (the window
itself does not count: the MAUI client's controls stayed visible while the card's window was hidden). Its AutomationId
is its name; its path is the ids of itself and its identified ancestors; its item is the nearest one tagged at or
above it (MAUI's inherited BindingContext).
"""

from __future__ import annotations

from collections.abc import Iterator, Mapping, Sequence
from dataclasses import dataclass, field
from typing import Protocol


@dataclass(frozen=True, slots=True)
class Bounds:
    """A control's frame in its window's coordinates."""

    x: float
    y: float
    width: float
    height: float

    def to_json(self) -> dict[str, float]:
        return {"x": round(self.x, 1), "y": round(self.y, 1), "width": self.width, "height": self.height}


@dataclass(frozen=True, slots=True)
class OptionData:
    """A select's option: the value `select` takes and the text it shows."""

    value: str
    text: str


@dataclass(frozen=True, slots=True)
class NodeFacts:
    """What the toolkit tells about one node.

    text: its own text (a label's, a text field's, a button's caption).
    state: the state properties it has, by their camelCase names (`isChecked`, `selectedValue`, `placeholder`…).
    options: a select's options, None for anything else.
    """

    type_name: str
    text: str | None = None
    enabled: bool = True
    bounds: Bounds | None = None
    state: Mapping[str, object] = field(default_factory=dict[str, object])
    options: tuple[OptionData, ...] | None = None
    tooltip: str | None = None


class UiTree[N](Protocol):
    def windows(self) -> Sequence[tuple[str, N]]:
        """The app's open windows with their names (`card`, `history`, `settings`)."""
        ...

    def children(self, node: N) -> Sequence[N]: ...

    def parent(self, node: N) -> N | None:
        """None for a window (and for a control taken out of its window)."""
        ...

    def is_window(self, node: N) -> bool: ...

    def automation_id(self, node: N) -> str | None: ...

    def visible_self(self, node: N) -> bool:
        """The node alone is visible (its ancestors aside); a window always is."""
        ...

    def label_text(self, node: N) -> str | None:
        """The text the node shows as a label (for its ancestors' `texts`), None when it is no label."""
        ...

    def own_model(self, node: N) -> object | None:
        """The item the node itself is tagged with."""
        ...

    def facts(self, node: N) -> NodeFacts: ...


def descendants[N](tree: UiTree[N], node: N) -> Iterator[N]:
    """Depth first, in visual order; the node itself not included."""
    stack = list(reversed(tree.children(node)))
    while stack:
        current = stack.pop()
        yield current
        stack.extend(reversed(tree.children(current)))


def ancestry[N](tree: UiTree[N], node: N) -> Iterator[N]:
    """The node, then its parents up to and including its window."""
    current: N | None = node
    while current is not None:
        yield current
        current = tree.parent(current)


def window_of[N](tree: UiTree[N], node: N) -> N:
    top = node
    for current in ancestry(tree, node):
        top = current
    return top


def window_name_of[N](tree: UiTree[N], node: N) -> str | None:
    top = window_of(tree, node)
    if not tree.is_window(top):
        return None
    return next((name for name, window in tree.windows() if window is top), None)


def path_of[N](tree: UiTree[N], node: N) -> str:
    """The AutomationId path from the window to the node: the ids of the node and its identified ancestors."""
    ids = [
        automation_id
        for current in ancestry(tree, node)
        if not tree.is_window(current) and (automation_id := tree.automation_id(current))
    ]
    return " > ".join(reversed(ids))


def is_shown[N](tree: UiTree[N], node: N) -> bool:
    return all(tree.visible_self(current) for current in ancestry(tree, node))


def model_of[N](tree: UiTree[N], node: N) -> object | None:
    """The item the node shows: its own, else the nearest ancestor's."""
    return next((item for current in ancestry(tree, node) if (item := tree.own_model(current)) is not None), None)
