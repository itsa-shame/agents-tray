"""What the test engine reads from the widgets beside GTK's own state (the C# views' BindingContext and the state
properties of the app's own controls; docs/testing/harness/README.md, "Engine protocol").

A widget the harness locates carries its AutomationId as its GTK name (`widget.set_name("tile:main")`). An identified
widget bound to a view-model item gets `tag_model(widget, item)`: the engine reports the item's plain values as the
control's `model` (a session row: `Row.Working`, `Row.PercentText`…), and the widgets inside it inherit the item, as
MAUI's BindingContext does. A widget whose state GTK cannot tell (an app-drawn radio row, a search hit) gets
`tag_state(widget, lambda: {"isChecked": …, "isMatch": …})`, read when the engine looks.

Plain Python, no gi: in a build without the engine the tags are two attributes nobody reads.
"""

from __future__ import annotations

from collections.abc import Callable, Mapping
from typing import cast

MODEL_ATTRIBUTE = "at_model"
"""The view-model item an identified widget shows (C#'s BindingContext)."""
STATE_ATTRIBUTE = "at_state"
"""A callable answering the widget's state properties by their camelCase names (`isChecked`, `detail`, `isMatch`)."""

type StateSource = Callable[[], Mapping[str, object]]


def tag_model[W](widget: W, item: object) -> W:
    """Binds `widget` to `item` for the test engine; returns the widget, so a view can tag as it builds."""
    setattr(widget, MODEL_ATTRIBUTE, item)
    return widget


def model_of(widget: object) -> object | None:
    """The item `widget` itself was tagged with (not its parents'), or None."""
    item: object | None = getattr(widget, MODEL_ATTRIBUTE, None)
    return item


def tag_state[W](widget: W, state: StateSource) -> W:
    """Gives `widget` state properties the engine reports as they are when it looks."""
    setattr(widget, STATE_ATTRIBUTE, state)
    return widget


def state_of(widget: object) -> Mapping[str, object]:
    """The state properties `widget` was tagged with (empty without a tag)."""
    source: object = getattr(widget, STATE_ATTRIBUTE, None)
    if not callable(source):
        return {}
    values: object = source()
    if not isinstance(values, Mapping):
        return {}
    return {str(key): value for key, value in cast(Mapping[object, object], values).items()}
