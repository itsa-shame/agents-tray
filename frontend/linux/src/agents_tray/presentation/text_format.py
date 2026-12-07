""".NET's `string.Format(CultureInfo.InvariantCulture, format, values)` for the texts' composite formats.

The texts (Strings.resx) hold only plain items, `{0}`, `{1}`, `{2}`, and their call sites in the MAUI client pass
strings and integers (UI/Resources/Texts*.cs, UI/Common/Text/Formatting.cs, the view models). So this renders an item's
index and alignment as .NET does and rejects a format specifier (`{0:N0}`) instead of guessing it; a bad format fails
with `ValueError` where .NET throws FormatException.
"""

from __future__ import annotations

import math
import re
from decimal import Decimal

# A format item `{index[,alignment][:format]}`, an escaped brace, or a lone brace (a mistake in the format).
_TOKEN = re.compile(r"\{\{|\}\}|\{(\d+) *(?:, *(-?\d+) *)?(?::([^{}]*))?\}|[{}]")

# Double.ToString() switches to E notation past these decimal-point positions (Number.Formatting.cs: FormatGeneral).
_DOUBLE_PRECISION = 15
_SMALLEST_FIXED_SCALE = -3


def format_invariant(format_text: str, *values: object) -> str:
    """`format_text` with each `{n}` replaced by `values[n]` rendered as .NET's invariant culture renders it."""
    parts: list[str] = []
    position = 0
    for match in _TOKEN.finditer(format_text):
        parts.append(format_text[position : match.start()])
        position = match.end()
        token = match.group(0)
        if token in ("{{", "}}"):
            parts.append(token[0])
        elif match.group(1) is None:
            raise ValueError(f"Input string was not in a correct format: {format_text!r}")
        else:
            parts.append(_item(format_text, values, match))
    parts.append(format_text[position:])
    return "".join(parts)


def dotnet_text(value: object) -> str:
    """`value.ToString()` under the invariant culture, for the values the texts are formatted with."""
    match value:
        case None:
            return ""
        case bool():
            return "True" if value else "False"
        case int():
            return str(value)
        case float():
            return dotnet_double(value)
        case _:
            return str(value)


def dotnet_double(value: float) -> str:
    """`double.ToString(CultureInfo.InvariantCulture)`: the shortest round-trip digits, E notation if large or small."""
    if math.isnan(value):
        return "NaN"
    if math.isinf(value):
        return "Infinity" if value > 0 else "-Infinity"
    sign = "-" if math.copysign(1.0, value) < 0 else ""
    if value == 0:
        return sign + "0"
    shortest = Decimal(repr(abs(value))).normalize()
    _, digit_tuple, exponent = shortest.as_tuple()
    digits = "".join(str(digit) for digit in digit_tuple)
    scale = len(digits) + int(exponent)  # the value is 0.<digits> times ten to the scale
    if scale > max(len(digits), _DOUBLE_PRECISION) or scale < _SMALLEST_FIXED_SCALE:
        mantissa = digits[0] + ("." + digits[1:] if len(digits) > 1 else "")
        power = scale - 1
        return f"{sign}{mantissa}E{'+' if power >= 0 else '-'}{abs(power):02d}"
    if scale <= 0:
        return f"{sign}0.{'0' * -scale}{digits}"
    if scale >= len(digits):
        return sign + digits + "0" * (scale - len(digits))
    return f"{sign}{digits[:scale]}.{digits[scale:]}"


def round_away_from_zero(value: float) -> float:
    """`Math.Round(value, MidpointRounding.AwayFromZero)`: a half goes away from zero (0.5 → 1, -2.5 → -3)."""
    if math.isnan(value) or math.isinf(value):
        return value
    fraction, whole = math.modf(value)
    return whole + math.copysign(1.0, fraction) if abs(fraction) >= 0.5 else whole


def _item(format_text: str, values: tuple[object, ...], match: re.Match[str]) -> str:
    index = int(match.group(1))
    if index >= len(values):
        raise ValueError(f"Index {index} is out of the {len(values)} values of {format_text!r}")
    if match.group(3):
        raise ValueError(f"Format specifiers are not supported: {match.group(0)!r} in {format_text!r}")
    text = dotnet_text(values[index])
    alignment = match.group(2)
    if alignment is None:
        return text
    width = int(alignment)
    return text.ljust(-width) if width < 0 else text.rjust(width)
