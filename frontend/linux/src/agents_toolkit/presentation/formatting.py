"""Short numbers, durations and percents the card and the tips show (UI/Common/Text/Formatting.cs)."""

from __future__ import annotations

import math
from datetime import timedelta

from agents_toolkit.presentation.text_format import dotnet_double, format_invariant, round_away_from_zero
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import Language

_MINUTES_PER_DAY = 24 * 60
_MINUTE = timedelta(minutes=1)


def tokens(count: int) -> str:
    """412k, 1.2M: rounded to thousands, millions cut to one decimal."""
    if count >= 1_000_000:
        tenths = count // 100_000  # C#: Math.Floor(count / 100_000.0) / 10, written "0.#"
        whole, tenth = divmod(tenths, 10)
        return f"{whole}.{tenth}M" if tenth else f"{whole}M"
    if count >= 1_000:
        return dotnet_double(round_away_from_zero(count / 1_000.0)) + "k"
    return str(count)


def duration(span: timedelta, language: Language) -> str:
    """A countdown or an age with at most two units: 3d 4h, 2h 14m, 45m, <1m."""
    total_minutes = max(0, span // _MINUTE)
    texts = texts_for(language)
    if total_minutes < 1:
        return texts.duration_under_minute
    days = total_minutes // _MINUTES_PER_DAY
    hours = total_minutes % _MINUTES_PER_DAY // 60
    minutes = total_minutes % 60
    if days > 0:
        return _join(_unit(texts.duration_days, days), _unit(texts.duration_hours, hours) if hours > 0 else None)
    if hours > 0:
        return _join(
            _unit(texts.duration_hours, hours), _unit(texts.duration_minutes, minutes) if minutes > 0 else None
        )
    return _unit(texts.duration_minutes, minutes)


def size(count: int, language: Language) -> str:
    """A size in the language's units, decimal (MB = 10⁶ bytes, as downloads count): 950 KB, 12.4 MB, 1.2 GB; a
    comma for the point in Russian (the Windows client's Formatting.Size)."""
    texts = texts_for(language)
    if count >= 1_000_000_000:
        value, unit = count / 1e9, texts.size_gigabytes
    elif count >= 1_000_000:
        value, unit = count / 1e6, texts.size_megabytes
    elif count >= 1_000:
        value, unit = count / 1e3, texts.size_kilobytes
    else:
        value, unit = float(max(0, count)), texts.size_bytes
    if value >= 100 or count < 1_000:
        # Math.Round: to even, as .NET's default rounding does.
        number = str(round(value))
    else:
        tenths = math.floor(value * 10)
        whole, tenth = divmod(tenths, 10)
        number = f"{whole}.{tenth}" if tenth else str(whole)
    return format_invariant(unit, number.replace(".", ",") if language == Language.RU else number)


def percent(value: float) -> str:
    """42%: clamped to 0–100 and rounded half away from zero."""
    clamped = value if math.isnan(value) else min(max(value, 0.0), 100.0)
    return dotnet_double(round_away_from_zero(clamped)) + "%"


def _join(first: str, second: str | None) -> str:
    return first if second is None else f"{first} {second}"


def _unit(format_text: str, value: int) -> str:
    return format_invariant(format_text, value)
