"""The design's outlines drawn with cairo (what MAUI's Path shapes did in UI/Common/Controls)."""

from __future__ import annotations

from typing import Any

import cairo

from agents_toolkit.design import icons
from agents_toolkit.design.outline import ClosePath, CurveTo, FillRule, LineTo, MoveTo, Outline
from agents_toolkit.design.rgba import Rgba

type Context = cairo.Context[Any]
"""What a GTK draw function hands over: a context on any surface."""

GLYPH_STROKE = 1.2
"""The icons' stroke at their 12-unit design size (Glyph.cs)."""


def trace(cr: Context, outline: Outline) -> None:
    for command in outline.commands:
        match command:
            case MoveTo(x=x, y=y):
                cr.move_to(x, y)
            case LineTo(x=x, y=y):
                cr.line_to(x, y)
            case CurveTo(x1=x1, y1=y1, x2=x2, y2=y2, x=x, y=y):
                cr.curve_to(x1, y1, x2, y2, x, y)
            case ClosePath():
                cr.close_path()


def set_color(cr: Context, color: Rgba) -> None:
    cr.set_source_rgba(*color.unit())


def fill(cr: Context, outline: Outline, color: Rgba) -> None:
    cr.new_path()
    cr.set_fill_rule(cairo.FILL_RULE_EVEN_ODD if outline.fill_rule is FillRule.EVEN_ODD else cairo.FILL_RULE_WINDING)
    trace(cr, outline)
    set_color(cr, color)
    cr.fill()


def stroke(cr: Context, outline: Outline, color: Rgba, width: float, round_caps: bool = True) -> None:
    cr.new_path()
    trace(cr, outline)
    cr.set_line_width(width)
    cr.set_line_cap(cairo.LINE_CAP_ROUND if round_caps else cairo.LINE_CAP_BUTT)
    cr.set_line_join(cairo.LINE_JOIN_ROUND)
    set_color(cr, color)
    cr.stroke()


def glyph(cr: Context, data: str, size: float, color: Rgba) -> None:
    """A 12×12 stroke icon in a `size` box: at the design size as drawn, else fitted (Glyph.cs: Icons.Fitted)."""
    outline = icons.parse(data) if size == icons.DESIGN_SIZE else icons.fitted(data, size)
    stroke(cr, outline, color, GLYPH_STROKE)


def rounded_rectangle(cr: Context, x: float, y: float, w: float, h: float, r: float) -> None:
    r = min(r, w / 2, h / 2)
    cr.new_path()
    cr.arc(x + w - r, y + r, r, -1.5708, 0)
    cr.arc(x + w - r, y + h - r, r, 0, 1.5708)
    cr.arc(x + r, y + h - r, r, 1.5708, 3.14159)
    cr.arc(x + r, y + r, r, 3.14159, 4.71239)
    cr.close_path()
