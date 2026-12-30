"""What a `waitFor` waits for, and one look at the control (Commands/Models/WaitCondition.cs, WaitCheck.cs).

A state (`attached`, `detached`, `visible`, `hidden`, `enabled`, `disabled`, `actionable` = shown, enabled and laid out:
a control GTK has not given a size yet, as in a window just shown, takes no click), a text
shown exactly or in part, and property values (`{"match": {"model.Row.Working": true, "model.Row.PercentText":
"40%"}}`; a path walks the properties' objects, and a key with dots of its own is found whole).
"""

from __future__ import annotations

import json
from collections.abc import Mapping
from dataclasses import dataclass, field

from agents_toolkit.testengine.element_props import element_props
from agents_toolkit.testengine.errors import bad_params
from agents_toolkit.testengine.finder import find_one
from agents_toolkit.testengine.rpc_params import RpcParams, UiTarget, as_object
from agents_toolkit.testengine.tree import UiTree, is_shown

STATES = ("attached", "detached", "visible", "hidden", "enabled", "disabled", "actionable")

type Props = Mapping[str, object]


@dataclass(frozen=True, slots=True)
class WaitCondition:
    state: str = "attached"
    text: str | None = None
    contains: str | None = None
    match: Mapping[str, object] = field(default_factory=dict[str, object])

    @staticmethod
    def from_params(params: RpcParams) -> WaitCondition:
        state = params.optional_string("state") or "attached"
        if state not in STATES:
            raise bad_params(f"'state' must be one of {', '.join(STATES)}.")
        match: dict[str, object] = {}
        raw = params.raw.get("match")
        if raw is not None:
            values = as_object(raw)
            if values is None:
                raise bad_params("'match' must be an object.")
            match = values
        return WaitCondition(state, params.optional_string("text"), params.optional_string("contains"), match)

    def describe(self) -> str:
        """The condition in words, for a timeout's message."""
        parts = [self.state]
        if self.text is not None:
            parts.append(f"with text '{self.text}'")
        if self.contains is not None:
            parts.append(f"containing '{self.contains}'")
        if self.match:
            pairs = ", ".join(f"{key}={json.dumps(value, ensure_ascii=False)}" for key, value in self.match.items())
            parts.append("matching " + pairs)
        return " ".join(parts)

    def text_matches(self, props: Props | None) -> bool:
        if self.text is None and self.contains is None:
            return True
        if props is None:
            return False
        shown: list[str] = []
        own = props.get("text")
        if isinstance(own, str):
            shown.append(own)
        inner = props.get("texts")
        if isinstance(inner, list):
            shown.extend(item for item in inner if isinstance(item, str))  # pyright: ignore[reportUnknownVariableType]
        return (self.text is None or self.text in shown) and (
            self.contains is None or any(self.contains in item for item in shown)
        )

    def values_match(self, props: Props | None) -> bool:
        if not self.match:
            return True
        if props is None:
            return False
        for path, expected in self.match.items():
            found, actual = _resolve(props, path)
            if not found or not _same(expected, actual):
                return False
        return True


def reached(state: str, found: bool, shown: bool, enabled: bool, laid_out: bool = True) -> bool:
    """Whether a control in this condition is in `state` (`found` False: none matches; `laid_out` False: it has no
    size yet)."""
    match state:
        case "attached":
            return found
        case "detached":
            return not found
        case "visible":
            return found and shown
        case "hidden":
            return not (found and shown)
        case "enabled":
            return found and enabled
        case "actionable":
            return found and shown and enabled and laid_out
        case _:
            return found and not enabled


@dataclass(frozen=True, slots=True)
class WaitCheck:
    """One look at a waited-for control: whether the wait is over, and its properties as seen."""

    done: bool
    props: dict[str, object] | None


def wait_check[N](tree: UiTree[N], target: UiTarget, condition: WaitCondition) -> WaitCheck:
    node = find_one(tree, target)
    props = element_props(tree, node) if node is not None else None
    shown = node is not None and is_shown(tree, node)
    enabled = props is None or props.get("enabled") is not False
    done = (
        reached(condition.state, node is not None, shown, enabled, _laid_out(props))
        and condition.text_matches(props)
        and condition.values_match(props)
    )
    return WaitCheck(done, props)


def _laid_out(props: Props | None) -> bool:
    """Whether the control has a size: its bounds are not empty (a control without bounds, as a menu entry, counts)."""
    bounds = props.get("bounds") if props is not None else None
    if not isinstance(bounds, Mapping):
        return True
    box: Mapping[str, object] = bounds  # pyright: ignore[reportUnknownVariableType]
    width, height = box.get("width"), box.get("height")
    return not (isinstance(width, int | float) and isinstance(height, int | float)) or (width > 0 and height > 0)


def _resolve(node: object, path: str) -> tuple[bool, object]:
    if not isinstance(node, Mapping):
        return False, None
    values: Mapping[str, object] = node  # pyright: ignore[reportUnknownVariableType]
    if path in values:
        return True, values[path]
    head, dot, rest = path.partition(".")
    if not dot or not head or head not in values:
        return False, None
    return _resolve(values[head], rest)


def _same(expected: object, actual: object) -> bool:
    if expected is None:
        return actual is None
    if isinstance(expected, bool):
        return actual is expected
    if isinstance(expected, int | float):
        return isinstance(actual, int | float) and not isinstance(actual, bool) and float(expected) == float(actual)
    if isinstance(expected, str):
        return expected == _invariant_text(actual)
    return False


def _invariant_text(value: object) -> str:
    """C#'s Convert.ToString(value, InvariantCulture): "" for null, True / False, 40 for 40.0."""
    if value is None:
        return ""
    if isinstance(value, bool):
        return "True" if value else "False"
    if isinstance(value, float) and value.is_integer():
        return str(int(value))
    return str(value)
