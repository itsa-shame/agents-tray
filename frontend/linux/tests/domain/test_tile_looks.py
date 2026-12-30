"""Subscription tiles' looks and colours (Domain.Tests/Config/TileLooksTests.cs)."""

from __future__ import annotations

from collections.abc import Mapping

from agents_toolkit.domain import tile_looks
from agents_toolkit.protocol.models import TileColor, TileLook

HIDDEN = TileLook(hidden=True, color=TileColor.NONE)
BLUE = TileLook(hidden=False, color=TileColor.BLUE)


def looks(*entries: tuple[str, TileLook]) -> Mapping[str, TileLook]:
    result = tile_looks.NONE
    for key, look in entries:
        result = tile_looks.with_look(result, key, look)
    return result


def test_a_subscription_without_an_entry_has_the_default_look() -> None:
    assert tile_looks.look_for(tile_looks.NONE, "work") == tile_looks.DEFAULT_LOOK
    assert tile_looks.find(tile_looks.NONE, "work") is None
    assert not tile_looks.is_hidden(tile_looks.NONE, "work")
    assert tile_looks.is_empty(tile_looks.NONE)


def test_with_keeps_a_default_look_and_normalizing_drops_it() -> None:
    entries = looks(("work", HIDDEN), ("main", tile_looks.DEFAULT_LOOK))

    assert tile_looks.find(entries, "main") == tile_looks.DEFAULT_LOOK
    assert tile_looks.is_hidden(entries, "work")
    assert tile_looks.find(tile_looks.normalized(entries), "main") is None
    assert tile_looks.find(tile_looks.normalized(entries), "work") == HIDDEN


def test_merging_puts_the_overrides_over_the_looks_and_drops_default_ones() -> None:
    saved = looks(("work", HIDDEN), ("main", BLUE))
    overrides = looks(("work", tile_looks.DEFAULT_LOOK), ("codex", HIDDEN))

    merged = tile_looks.merge(saved, overrides)

    assert tile_looks.find(merged, "work") is None
    assert tile_looks.look_for(merged, "main") == BLUE
    assert tile_looks.is_hidden(merged, "codex")


def test_showing_all_brings_every_hidden_tile_back_and_keeps_the_colours() -> None:
    entries = looks(("work", HIDDEN), ("main", TileLook(hidden=True, color=TileColor.TEAL)), ("codex", BLUE))

    shown = tile_looks.showing_all(entries)

    assert not any(entry.look.hidden for entry in tile_looks.entries(shown))
    assert tile_looks.find(shown, "work") is None
    assert tile_looks.look_for(shown, "main") == TileLook(hidden=False, color=TileColor.TEAL)
    assert tile_looks.look_for(shown, "codex") == BLUE


def test_looks_compare_by_value_whatever_the_order_they_were_set_in() -> None:
    first = looks(("work", HIDDEN), ("main", BLUE))
    second = looks(("main", BLUE), ("work", HIDDEN))

    assert first == second
    assert list(first) == list(second) == ["main", "work"]
    assert first != tile_looks.with_look(second, "work", tile_looks.DEFAULT_LOOK)
    assert first != tile_looks.NONE


def test_where_keeps_the_entries_asked_for() -> None:
    entries = looks(("work", HIDDEN), ("main", BLUE))

    kept = tile_looks.where(entries, lambda _, look: look.hidden)

    assert kept == looks(("work", HIDDEN))


def test_counts_the_hidden_tiles_among_the_given_subscriptions() -> None:
    entries = looks(("work", HIDDEN), ("gone", HIDDEN), ("main", BLUE))

    assert tile_looks.hidden_count(entries, ["main", "work", "codex"]) == 1


def test_colour_codes_read_back_and_unknown_ones_are_none() -> None:
    for color in tile_looks.ALL_COLORS:
        assert tile_looks.parse_color(tile_looks.color_code(color)) == color

    assert tile_looks.color_code(TileColor.BLUE) == "blue"
    assert tile_looks.parse_color(" Blue ") == TileColor.BLUE
    assert tile_looks.parse_color("magenta") is None
    assert tile_looks.parse_color(None) is None


def test_entries_are_ordered_by_id() -> None:
    entries = tile_looks.entries(looks(("work", HIDDEN), ("codex", BLUE), ("main", HIDDEN)))

    assert [entry.account_id for entry in entries] == ["codex", "main", "work"]
    assert tile_looks.is_default(tile_looks.DEFAULT_LOOK)
    assert not tile_looks.is_default(BLUE)
