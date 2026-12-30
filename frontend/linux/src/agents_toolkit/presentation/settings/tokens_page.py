"""What Settings › Agents › MCP server shows of the tokens (WinUI/Components/Mcp/Helpers/TokensPage.cs;
docs/mcp-tokens/PLAN.md)."""

from __future__ import annotations

import itertools
from collections.abc import Sequence
from dataclasses import dataclass

from agents_toolkit.domain import agent_tokens, agents
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentSessions, AgentToken


@dataclass(frozen=True, slots=True, kw_only=True)
class TokenRow:
    """A row of the tokens table: a click selects it, a double click opens its sheet."""

    id: str
    name: str
    rights: str
    """What it allows, in a few words."""
    subscriptions: str
    """The subscriptions that have it, by agent and name."""
    is_selected: bool

    @property
    def row_id(self) -> str:
        """The row's id for the test engine: tokens' own ids are made up anew each time."""
        return "token:" + self.name


@dataclass(frozen=True, slots=True, kw_only=True)
class TokenSubscriptionRow:
    """A subscription in a token's sheet: ticked when it has the token."""

    id: str
    text: str
    note: str
    """Which other token it has now and would lose; empty otherwise."""
    is_checked: bool

    @property
    def row_id(self) -> str:
        return "token-subscription:" + self.id


def rows(
    tokens: Sequence[AgentToken], selected: str | None, tiles: Sequence[AccountRow], t: Texts
) -> tuple[TokenRow, ...]:
    return tuple(
        TokenRow(
            id=token.id,
            name=token.name,
            rights=rights(token.allowed, t),
            subscriptions=_subscriptions_of(token, tiles, t),
            is_selected=token.id == selected,
        )
        for token in tokens
    )


def rights(allowed: AgentSessions, t: Texts) -> str:
    """ "open and send; run without a terminal"."""
    opens = ((t.token_allows_send if allowed.send else t.token_allows_open),) if allowed.open else ()
    headless = (t.token_allows_headless,) if allowed.headless else ()
    return "; ".join((*opens, *headless))


def local(tiles: Sequence[AccountRow]) -> tuple[AccountRow, ...]:
    """The subscriptions a token can be given: this computer's."""
    return tuple(tile for tile in tiles if tile.is_local)


def name_of(tile: AccountRow) -> str:
    return f"{agents.display_name(tile.agent)} · {tile.name}"


def new(tokens: Sequence[AgentToken], t: Texts) -> AgentToken:
    """A token to start from: the first free "Token n", which may open sessions and brings the skill."""
    names = (t.format_with(t.new_token_name, number) for number in itertools.count(1))
    name = next(name for name in names if not agent_tokens.is_taken(tokens, "", name))
    allowed = AgentSessions(open=True)
    return AgentToken(id=agent_tokens.new_id(), name=name, allowed=allowed, subscriptions=(), skill=True)


def _subscriptions_of(token: AgentToken, tiles: Sequence[AccountRow], t: Texts) -> str:
    names = tuple(name_of(tile) for tile in local(tiles) if tile.id in token.subscriptions)
    return ", ".join(names) if names else t.token_no_subscriptions
