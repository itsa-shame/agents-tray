"""Each subscription tile's look, by the subscription's id (Domain/Config/TileLooks.cs, TileColors.cs,
AccountTileLook.cs).

config `tiles` is a `Mapping[str, TileLook]`; a subscription without an entry looks as by default (shown, no
background). Hiding only takes the tile out of the card. The mappings these functions return are ordered by id
(StringComparer.Ordinal), as C#'s sorted dictionary enumerates them; equality ignores the order either way.
"""

from __future__ import annotations

import dataclasses
from collections.abc import Callable, Iterable, Mapping
from dataclasses import dataclass
from types import MappingProxyType

from agents_toolkit.domain.text import lower_invariant, ordinal_key, trim
from agents_toolkit.protocol.models import TileColor, TileLook

MAX_ENTRIES = 256
"""More entries than this in the settings are ignored (stored rows cannot make the card slow)."""

DEFAULT_LOOK = TileLook(hidden=False, color=TileColor.NONE)
NONE: Mapping[str, TileLook] = MappingProxyType({})

ALL_COLORS: tuple[TileColor, ...] = tuple(TileColor)
"""TileColors.All: every background in the enum's order."""


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountTileLook:
    """A subscription tile's look by the subscription's id: one entry of the looks."""

    account_id: str
    look: TileLook


# TileLook


def is_default(look: TileLook) -> bool:
    return look == DEFAULT_LOOK


# TileColors


def color_code(color: TileColor) -> str:
    """The stored code: the colour's name in lower case."""
    return lower_invariant(color.value)


def parse_color(code: str | None) -> TileColor | None:
    """The colour with this code, case and surrounding white space aside; None for a code it does not know."""
    if code is None:
        return None
    wanted = lower_invariant(trim(code))
    return next((color for color in ALL_COLORS if color_code(color) == wanted), None)


# TileLooks


def is_empty(tiles: Mapping[str, TileLook]) -> bool:
    return len(tiles) == 0


def entries(tiles: Mapping[str, TileLook]) -> tuple[AccountTileLook, ...]:
    """The entries, ordered by id."""
    return tuple(AccountTileLook(account_id=key, look=look) for key, look in _sorted(tiles.items()).items())


def look_for(tiles: Mapping[str, TileLook], account_id: str) -> TileLook:
    """TileLooks.For: the subscription's look, the default one without an entry."""
    return tiles.get(account_id, DEFAULT_LOOK)


def find(tiles: Mapping[str, TileLook], account_id: str) -> TileLook | None:
    """The entry itself; None when the subscription has none."""
    return tiles.get(account_id)


def is_hidden(tiles: Mapping[str, TileLook], account_id: str) -> bool:
    return look_for(tiles, account_id).hidden


def hidden_count(tiles: Mapping[str, TileLook], account_ids: Iterable[str]) -> int:
    """How many of `account_ids` are hidden (entries of removed subscriptions do not count)."""
    return sum(1 for account_id in account_ids if is_hidden(tiles, account_id))


def with_look(tiles: Mapping[str, TileLook], account_id: str, look: TileLook) -> Mapping[str, TileLook]:
    """TileLooks.With: `account_id` looking like `look`. A default look stays as an entry: in a draft it undoes a saved
    one."""
    return _sorted([*tiles.items(), (account_id, look)])


def merge(tiles: Mapping[str, TileLook], overrides: Mapping[str, TileLook]) -> Mapping[str, TileLook]:
    """These looks with `overrides` over them, without default entries: what a draft saves."""
    return normalized(_sorted([*tiles.items(), *overrides.items()]))


def normalized(tiles: Mapping[str, TileLook]) -> Mapping[str, TileLook]:
    """Without default entries: how the looks are kept in the config."""
    return where(tiles, lambda _, look: not is_default(look))


def where(tiles: Mapping[str, TileLook], keep: Callable[[str, TileLook], bool]) -> Mapping[str, TileLook]:
    """The entries `keep` is true for."""
    return _sorted([(key, look) for key, look in tiles.items() if keep(key, look)])


def showing_all(tiles: Mapping[str, TileLook]) -> Mapping[str, TileLook]:
    """Every hidden tile shown again, the colours kept."""
    return normalized(_sorted([(key, dataclasses.replace(look, hidden=False)) for key, look in tiles.items()]))


def _sorted(items: Iterable[tuple[str, TileLook]]) -> dict[str, TileLook]:
    merged = dict(items)
    return {key: merged[key] for key in sorted(merged, key=ordinal_key)}
