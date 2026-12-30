"""What the engine reports about a control and journals before and after an action (Services/Ui/ElementProps.cs).

Its type and id, its path and window, visible / enabled, its place in the window, its text, the item's type
(`context`), the state properties it has, a select's options, its tooltip, the texts shown inside it, and for an
identified control the plain values of the item it shows (`model`).
"""

from __future__ import annotations

from agents_toolkit.testengine.model_props import model_props, plain_value
from agents_toolkit.testengine.tree import UiTree, descendants, is_shown, model_of, path_of, window_name_of

MAX_TEXTS = 12


def element_props[N](tree: UiTree[N], node: N) -> dict[str, object]:
    facts = tree.facts(node)
    automation_id = tree.automation_id(node) or None
    model = model_of(tree, node)
    props: dict[str, object] = {
        "type": facts.type_name,
        "id": automation_id,
        "path": path_of(tree, node),
        "window": window_name_of(tree, node),
        "visible": is_shown(tree, node),
        "enabled": facts.enabled,
        "bounds": facts.bounds.to_json() if facts.bounds is not None else None,
        "text": facts.text,
        "context": type(model).__name__ if model is not None else None,
    }
    for name, value in facts.state.items():
        if value is not None:
            plain = plain_value(value)
            props[name] = plain if plain is not None else str(value)
    if facts.options is not None:
        props["options"] = [{"value": option.value, "text": option.text} for option in facts.options]
    if facts.tooltip:
        props["tooltip"] = facts.tooltip
    texts = shown_texts(tree, node)
    if texts:
        props["texts"] = texts
    if automation_id is not None and model is not None:
        values = model_props(model)
        if values:
            props["model"] = values
    return props


def shown_texts[N](tree: UiTree[N], node: N) -> list[str]:
    """The texts of the labels shown inside the node, in visual order, at most MAX_TEXTS."""
    texts: list[str] = []
    for current in descendants(tree, node):
        text = tree.label_text(current)
        if text and is_shown(tree, current):
            texts.append(text)
            if len(texts) >= MAX_TEXTS:
                break
    return texts
