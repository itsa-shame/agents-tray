from __future__ import annotations

import pytest

from agents_toolkit.design import icons
from agents_toolkit.design.outline import ClosePath, CurveTo, FillRule, LineTo, MoveTo, Outline
from agents_toolkit.protocol.models import TileMode


def _points(outline: Outline) -> list[tuple[float, float]]:
    points: list[tuple[float, float]] = []
    for command in outline.commands:
        match command:
            case MoveTo(x, y) | LineTo(x, y):
                points.append((x, y))
            case CurveTo(x1, y1, x2, y2, x, y):
                points.extend(((x1, y1), (x2, y2), (x, y)))
            case ClosePath():
                pass
    return points


@pytest.mark.parametrize("name", sorted(icons.ALL))
def test_every_icon_is_a_drawable_outline_on_the_12_grid(name: str) -> None:
    outline = icons.parse(icons.ALL[name])

    assert isinstance(outline.commands[0], MoveTo)
    assert all(0 <= v <= icons.DESIGN_SIZE for point in _points(outline) for v in point)


@pytest.mark.parametrize("name", sorted(icons.ALL))
def test_a_fitted_icon_fills_its_box_and_stays_inside(name: str) -> None:
    points = _points(icons.fitted(icons.ALL[name], 16))
    xs = [x for x, _ in points]
    ys = [y for _, y in points]

    assert min(*xs, *ys) >= 0
    assert max(*xs, *ys) <= 16
    assert max(max(xs) - min(xs), max(ys) - min(ys)) == pytest.approx(16, abs=1e-3)


def test_the_icons_circles_are_curves() -> None:
    history = icons.parse(icons.HISTORY)

    assert sum(isinstance(c, CurveTo) for c in history.commands) == 4
    assert history.commands[0] == MoveTo(1.5, 6)
    assert history.commands[1] == CurveTo(1.5, 3.5147, 3.5147, 1.5, 6, 1.5)


@pytest.mark.parametrize(
    ("view", "icon"), [(TileMode.ROW, icons.TILES), (TileMode.TWO_ROWS, icons.SMALL_ICONS), (TileMode.LIST, icons.LIST)]
)
def test_the_view_button_shows_the_current_view(view: TileMode, icon: str) -> None:
    assert icons.for_view(view) == icon


def test_the_robot_mark_fills_non_zero_so_its_face_is_cut_out() -> None:
    mark = icons.mark(16)

    assert mark.fill_rule is FillRule.NON_ZERO
    assert mark.commands[:2] == (MoveTo(3.7483, 6.1538), LineTo(12.2517, 6.1538))
    assert sum(isinstance(c, ClosePath) for c in mark.commands) == 8
