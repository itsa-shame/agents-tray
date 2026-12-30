from __future__ import annotations

import hashlib
import math

import pytest

from agents_toolkit.design import agent_marks, icons
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.protocol.models import AgentKind


def _is_finite_number(token: str) -> bool:
    try:
        return math.isfinite(float(token))
    except ValueError:
        return False


def _subpath_areas(data: str) -> list[float]:
    """The signed area of each subpath, from its points (a curve's end points are enough for its sign)."""
    areas: list[float] = []
    points: list[tuple[float, float]] = []
    tokens = data.split(" ")
    i = 0
    while i < len(tokens):
        match tokens[i]:
            case "M" | "L":
                points.append((float(tokens[i + 1]), float(tokens[i + 2])))
                i += 2
            case "C":
                points.append((float(tokens[i + 5]), float(tokens[i + 6])))
                i += 6
            case "Z":
                count = len(points)
                areas.append(
                    sum(
                        p[0] * points[(k + 1) % count][1] - points[(k + 1) % count][0] * p[1]
                        for k, p in enumerate(points)
                    )
                    / 2
                )
                points = []
            case _:
                pass
        i += 1
    return areas


@pytest.mark.parametrize("agent", list(AgentKind))
def test_every_agent_mark_is_absolute_lines_and_curves_with_finite_numbers(agent: AgentKind) -> None:
    tokens = agent_marks.mark_for(agent).path_data.split(" ")

    assert tokens[0] == "M"
    unexpected = [t for t in tokens if t not in ("M", "L", "C", "Z") and not _is_finite_number(t)]
    assert unexpected == []


def test_codex_holes_wind_against_its_square_so_any_fill_rule_leaves_them_open() -> None:
    """GTK fills non-zero whatever the rule: the holes stay holes only when they wind against the shape around them."""
    areas = _subpath_areas(agent_marks.mark_for(AgentKind.CODEX).path_data)

    assert len(areas) == 3
    assert all(math.copysign(1, hole) == -math.copysign(1, areas[0]) for hole in areas[1:])


def test_only_claude_keeps_its_brand_colour_the_others_follow_the_text_colour() -> None:
    assert agent_marks.mark_for(AgentKind.CLAUDE).brand == Rgba(0xD9, 0x77, 0x57)
    assert agent_marks.mark_for(AgentKind.CODEX).brand is None
    assert agent_marks.mark_for(AgentKind.ANTIGRAVITY).brand is None


@pytest.mark.parametrize(
    ("agent", "sha256"),
    [
        (AgentKind.CLAUDE, "3363b8cc322d7956e784adaed1a346c0fb130f1f72535fa6ae4561b51fd6c26e"),
        (AgentKind.CODEX, "d6ca6b3ad3c932b72182ff58962a918674e3d390f972de969634b8725c8d87e0"),
        (AgentKind.ANTIGRAVITY, "1d5326e1d002197e20940de61c7ad41188cefa48c08f446d2d65f7ce158b08bc"),
    ],
)
def test_the_simplified_marks_are_the_csharp_ones_character_for_character(agent: AgentKind, sha256: str) -> None:
    """Hashes of AgentMarks.For(agent).PathData as the C# code writes it."""
    assert hashlib.sha256(agent_marks.mark_for(agent).path_data.encode()).hexdigest() == sha256


@pytest.mark.parametrize("agent", list(AgentKind))
def test_a_mark_fits_its_box(agent: AgentKind) -> None:
    outline = icons.fitted(agent_marks.mark_for(agent).path_data, 22)

    assert not outline.is_empty
