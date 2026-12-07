"""Shortening a text with "…" in its middle (UI/Common/Text/MiddleEllipsis.cs).

Keeps a third of what fits from the text's start and two thirds from its end, where a path names its folder. The C#
client needed it where WinUI has no middle ellipsis; here it serves wherever a label measures its own text.
"""

from __future__ import annotations

from collections.abc import Callable
from typing import Final

ELLIPSIS: Final = "…"


def shorten(text: str, keep: int) -> str:
    """`text` with at most `keep` of its characters and "…" between them."""
    if keep >= len(text):
        return text
    if keep <= 0:
        return ELLIPSIS
    head = keep // 3
    tail = keep - head
    return text[:head] + ELLIPSIS + text[len(text) - tail :]


def fit(text: str, width: float, measure: Callable[[str], float]) -> str:
    """The longest `shorten` of `text` whose `measure` fits in `width`; the text itself when it fits, "…" when nothing
    does. A binary search over the number of characters kept: the measure grows with it."""
    if measure(text) <= width:
        return text
    low, high = 0, len(text) - 1
    while low < high:
        middle = (low + high + 1) // 2
        if measure(shorten(text, middle)) <= width:
            low = middle
        else:
            high = middle - 1
    return shorten(text, low)
