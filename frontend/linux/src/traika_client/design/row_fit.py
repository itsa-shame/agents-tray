"""Widths for items side by side in a row of limited width, the card's name rows (UI/Design/RowFit.cs).

Every item keeps its natural width while they fit; otherwise the items that may shrink give up the excess, the last one
first, each down to nothing, so a plan text goes before the name in front of it. Items that do not shrink keep their
width even when the row stays too wide.
"""

from __future__ import annotations

import math
from collections.abc import Sequence


def widths(natural: Sequence[float], shrinks: Sequence[bool], spacing: float, available: float) -> tuple[float, ...]:
    if len(natural) != len(shrinks):
        raise ValueError(f"{len(natural)} widths but {len(shrinks)} shrink flags")

    fitted = [max(0.0, width) for width in natural]
    if not fitted or math.isinf(available):
        return tuple(fitted)

    total = 0.0
    for width in fitted:  # in order, as LINQ's Sum adds (Python's sum() compensates)
        total += width
    excess = total + spacing * (len(fitted) - 1) - available
    for i in range(len(fitted) - 1, -1, -1):
        if excess <= 0:
            break
        if not shrinks[i]:
            continue
        taken = min(excess, fitted[i])
        fitted[i] -= taken
        excess -= taken
    return tuple(fitted)
