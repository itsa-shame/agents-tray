from __future__ import annotations

import pytest

from agents_toolkit.design import tile_tints
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.protocol.models import TileColor


@pytest.mark.parametrize("color", list(TileColor))
def test_every_colour_but_none_has_a_tint_in_both_themes(color: TileColor) -> None:
    light = tile_tints.tint(color, True)
    dark = tile_tints.tint(color, False)

    assert (light is None) == (color is TileColor.NONE)
    assert (dark is None) == (color is TileColor.NONE)


def test_a_tint_is_the_hue_at_more_alpha_on_dark() -> None:
    assert tile_tints.tint(TileColor.BLUE, True) == Rgba(0, 120, 212, 72)
    assert tile_tints.tint(TileColor.BLUE, False) == Rgba(0, 120, 212, 96)
    assert tile_tints.tint(TileColor.GRAY, True) == Rgba(122, 117, 116, 72)
