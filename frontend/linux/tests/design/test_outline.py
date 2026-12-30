from __future__ import annotations

import pytest

from agents_toolkit.design.outline import ClosePath, CurveTo, FillRule, LineTo, MoveTo, outline_of


def test_simplified_data_reads_as_drawing_commands() -> None:
    outline = outline_of("M 0 0 L 1 2 C 1 2 3 4 5 6 Z M -1.5 0.25 L 2 2")

    assert outline.commands == (
        MoveTo(0, 0),
        LineTo(1, 2),
        CurveTo(1, 2, 3, 4, 5, 6),
        ClosePath(),
        MoveTo(-1.5, 0.25),
        LineTo(2, 2),
    )
    assert outline.fill_rule is FillRule.EVEN_ODD


@pytest.mark.parametrize(("prefix", "rule"), [("F1", FillRule.NON_ZERO), ("F0", FillRule.EVEN_ODD)])
def test_a_xaml_fill_rule_in_front_picks_the_rule(prefix: str, rule: FillRule) -> None:
    outline = outline_of(f"{prefix} M 0 0 L 1 1")

    assert outline.fill_rule is rule
    assert outline.commands == (MoveTo(0, 0), LineTo(1, 1))


def test_empty_data_is_an_empty_outline() -> None:
    assert outline_of("").is_empty
    assert outline_of("  ").commands == ()


@pytest.mark.parametrize("data", ["M 0 0 A 1 1 0 0 1 2 2", "M 0", "M 0 0 L 1 x", "M,0,0"])
def test_data_that_is_not_simplified_is_rejected(data: str) -> None:
    with pytest.raises(ValueError):
        outline_of(data)
