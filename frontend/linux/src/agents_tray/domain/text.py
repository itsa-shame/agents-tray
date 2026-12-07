"""The .NET string semantics the C# Domain relies on (System.String: Trim, ToLowerInvariant, ToUpperInvariant, Length,
StringComparer.Ordinal / OrdinalIgnoreCase, char.IsControl, char.IsLetterOrDigit).

Python's own `strip`, `lower`, `upper` and `len` differ in edge cases (full vs simple case mapping, the final sigma,
U+001C..U+001F counted as white space, code points vs UTF-16 units), so the Domain modules use these instead.
"""

from __future__ import annotations

import unicodedata

# char.IsWhiteSpace: U+0009..U+000D, U+0020, U+0085, U+00A0 and the Zs, Zl, Zp categories.
_WHITESPACE = "".join(
    chr(code)
    for code in (
        *range(0x09, 0x0E),
        0x20,
        0x85,
        0xA0,
        0x1680,
        *range(0x2000, 0x200B),
        0x2028,
        0x2029,
        0x202F,
        0x205F,
        0x3000,
    )
)

_DOTTED_CAPITAL_I = chr(0x130)
_DOTLESS_SMALL_I = chr(0x131)
_LONG_S = chr(0x17F)
_BMP_LAST = 0xFFFF


def trim(value: str) -> str:
    """String.Trim(): without leading and trailing white space as .NET counts it."""
    return value.strip(_WHITESPACE)


def is_null_or_white_space(value: str | None) -> bool:
    """String.IsNullOrWhiteSpace."""
    return value is None or trim(value) == ""


def _lower_char(char: str) -> str:
    lowered = char.lower()
    if len(lowered) == 1:
        return lowered
    # The only character whose full lower-case mapping is longer: its simple mapping is a plain "i".
    return "i" if char == _DOTTED_CAPITAL_I else char


def _upper_char(char: str) -> str:
    upper = char.upper()
    if len(upper) == 1:
        return upper
    # A full mapping of several characters ("ß" -> "SS"): the simple one is the title case when that is one
    # character (Greek with ypogegrammeni), else none.
    title = char.title()
    return title if len(title) == 1 else char


def lower_invariant(value: str) -> str:
    """String.ToLowerInvariant(): each character's simple lower-case mapping, without context (no final sigma)."""
    return "".join(_lower_char(char) for char in value)


def upper_invariant(value: str) -> str:
    """String.ToUpperInvariant(): each character's simple upper-case mapping."""
    return "".join(_upper_char(char) for char in value)


def fold(value: str) -> str:
    """The key StringComparer.OrdinalIgnoreCase compares: simple upper case, except that "ı" and "ſ" stay themselves."""
    return "".join(char if char in (_DOTLESS_SMALL_I, _LONG_S) else _upper_char(char) for char in value)


def equals_ignore_case(first: str | None, second: str | None) -> bool:
    """string.Equals(first, second, StringComparison.OrdinalIgnoreCase); two nulls are equal."""
    if first is None or second is None:
        return first is None and second is None
    return fold(first) == fold(second)


def distinct_ignore_case(values: list[str]) -> list[str]:
    """Enumerable.Distinct(StringComparer.OrdinalIgnoreCase): each value once, first seen first."""
    seen: set[str] = set()
    kept: list[str] = []
    for value in values:
        key = fold(value)
        if key not in seen:
            seen.add(key)
            kept.append(value)
    return kept


def utf16_length(value: str) -> int:
    """String.Length: UTF-16 code units, so a character beyond the BMP counts twice."""
    return len(value) + sum(1 for char in value if ord(char) > _BMP_LAST)


def cut(value: str, max_length: int) -> str:
    """value[..Math.Min(value.Length, max_length)] in UTF-16 units, without splitting a surrogate pair (C# would)."""
    if utf16_length(value) <= max_length:
        return value
    units = 0
    for index, char in enumerate(value):
        units += 2 if ord(char) > _BMP_LAST else 1
        if units > max_length:
            return value[:index]
    return value


def ordinal_key(value: str) -> bytes:
    """A sort key that orders as StringComparer.Ordinal does: by UTF-16 code units."""
    return value.encode("utf-16-be", "surrogatepass")


def is_control(char: str) -> bool:
    """char.IsControl: the Cc category, U+0000..U+001F and U+007F..U+009F."""
    code = ord(char)
    return code < 0x20 or 0x7F <= code <= 0x9F


def is_letter_or_digit(char: str) -> bool:
    """char.IsLetterOrDigit on one UTF-16 unit: a letter or a decimal digit; a character beyond the BMP is neither."""
    if ord(char) > _BMP_LAST:
        return False
    category = unicodedata.category(char)
    return category.startswith("L") or category == "Nd"
