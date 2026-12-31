"""C#'s Math.Round in the forms the design code uses, bit for bit, so Python draws the same numbers and pixels."""

from __future__ import annotations

import math


def round_half_away(value: float) -> float:
    """`Math.Round(value, MidpointRounding.AwayFromZero)`: exact, unlike `floor(value + 0.5)`."""
    fraction, whole = math.modf(value)
    if abs(fraction) >= 0.5:
        whole += math.copysign(1.0, fraction)
    return whole


def round_digits(value: float, digits: int) -> float:
    """`Math.Round(value, digits)` (to even): .NET scales, rounds and scales back, where Python's round() would not."""
    if not math.isfinite(value) or abs(value) >= 1e16:
        return value
    power = 10.0**digits
    return round(value * power) / power


def format_number(value: float) -> str:
    """`Math.Round(value, 4).ToString("0.####", InvariantCulture)`, negative zero as "0"."""
    rounded = round_digits(value, 4)
    if rounded == 0:
        return "0"
    return f"{rounded:.4f}".rstrip("0").rstrip(".")
