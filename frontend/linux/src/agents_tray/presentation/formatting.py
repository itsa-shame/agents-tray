"""Short numbers, durations and percents the card and the tips show (UI/Common/Text/Formatting.cs)."""

from __future__ import annotations

import math
from datetime import timedelta

from agents_tray.presentation.text_format import dotnet_double, format_invariant, round_away_from_zero
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol.models import Language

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


def percent(value: float) -> str:
    """42%: clamped to 0–100 and rounded half away from zero."""
    clamped = value if math.isnan(value) else min(max(value, 0.0), 100.0)
    return dotnet_double(round_away_from_zero(clamped)) + "%"


def _join(first: str, second: str | None) -> str:
    return first if second is None else f"{first} {second}"


def _unit(format_text: str, value: int) -> str:
    return format_invariant(format_text, value)
