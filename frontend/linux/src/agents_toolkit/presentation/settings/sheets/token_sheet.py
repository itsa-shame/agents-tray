"""A token's sheet (docs/mcp-tokens/PLAN.md; the Windows client's Components/Mcp/ViewModels/TokenSheetViewModel.cs),
opened by "+", ✎ or a double click on its row: its name, what an agent with it may do, whether it brings the skill, and
the subscriptions that have it. Add / Done drafts the token (OK / Apply save it, and a new one gets its text then);
Cancel drops what was changed here."""

from __future__ import annotations

import dataclasses
from collections.abc import Callable, Sequence

from agents_toolkit.domain import agent_tokens
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings import tokens_page
from agents_toolkit.presentation.settings.tokens_page import TokenSubscriptionRow
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AgentSessions, AgentToken


class TokenSheet(SheetViewModel):
    def __init__(
        self,
        texts: Texts,
        token: AgentToken,
        tokens: Sequence[AgentToken],
        subscriptions: Sequence[AccountRow],
        keep: Callable[[AgentToken], None],
    ) -> None:
        """`token`: one of `tokens` (those the page shows), or a new one; `subscriptions`: this computer's; `keep`
        drafts the token."""
        super().__init__(texts)
        self._token = token
        self._tokens = tuple(tokens)
        self._subscriptions = tuple(subscriptions)
        self._keep = keep
        self._name = token.name
        self._allowed = token.allowed
        self._given = token.subscriptions
        self._skill = token.skill

    @property
    def is_new(self) -> bool:
        return agent_tokens.find(self._tokens, self._token.id) is None

    @property
    def name(self) -> str:
        """The name as typed."""
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        if value != self._name:
            self._name = value
            self.changed("name")
            self._raise_form()

    @property
    def allowed(self) -> AgentSessions:
        """`send` only with `open`: there is no prompt to send without a session."""
        return self._allowed

    @property
    def skill(self) -> bool:
        """The subscriptions' agents also get the skill that tells when and how to use the server."""
        return self._skill

    @property
    def subscription_rows(self) -> tuple[TokenSubscriptionRow, ...]:
        return tuple(
            TokenSubscriptionRow(
                id=tile.id,
                text=tokens_page.name_of(tile),
                note=self._note_of(tile.id),
                is_checked=tile.id in self._given,
            )
            for tile in self._subscriptions
        )

    @property
    def problem(self) -> str:
        """Why the token cannot be kept as it is; empty while it can, and for a name that is not typed yet."""
        if agent_tokens.is_taken(self._tokens, self._token.id, self._name):
            return self.t.token_name_taken
        return "" if agent_tokens.allows_any(self._allowed) else self.t.token_nothing_allowed

    @property
    def has_problem(self) -> bool:
        return len(self.problem) > 0

    @property
    def id(self) -> str:
        return "token"

    @property
    def title(self) -> str:
        if self.is_new:
            return self.t.new_token_title
        return self.t.format_with(self.t.edit_token_title, self._token.name)

    @property
    def primary_text(self) -> str | None:
        return self.t.config_add if self.is_new else self.t.config_done

    @property
    def primary_id(self) -> str:
        return "token-done"

    @property
    def can_primary(self) -> bool:
        return len(self._name.strip()) > 0 and not self.has_problem

    def toggle_open(self) -> None:
        self._allow(dataclasses.replace(self._allowed, open=not self._allowed.open))

    def toggle_send(self) -> None:
        self._allow(dataclasses.replace(self._allowed, send=not self._allowed.send))

    def toggle_headless(self) -> None:
        self._allow(dataclasses.replace(self._allowed, headless=not self._allowed.headless))

    def toggle_skill(self) -> None:
        self._skill = not self._skill
        self.changed("skill")

    def toggle_subscription(self, account_id: str) -> None:
        given = self._given
        self._given = tuple(own for own in given if own != account_id) if account_id in given else (*given, account_id)
        self.changed("subscription_rows")

    def _primary(self) -> None:
        self._keep(
            AgentToken(
                id=self._token.id,
                name=self._name.strip(),
                allowed=self._allowed,
                subscriptions=self._given,
                skill=self._skill,
            )
        )
        self.close()

    def _allow(self, allowed: AgentSessions) -> None:
        self._allowed = agent_tokens.normalized(allowed)
        self.changed("allowed")
        self._raise_form()

    def _note_of(self, account_id: str) -> str:
        other = agent_tokens.for_subscription(self._tokens, account_id)
        if other is None or other.id == self._token.id:
            return ""
        return self.t.format_with(self.t.token_taken_from, other.name)

    def _raise_form(self) -> None:
        self.changed("problem", "has_problem")
        self.raise_frame()
