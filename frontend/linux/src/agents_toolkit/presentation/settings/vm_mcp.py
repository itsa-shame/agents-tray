"""Settings › Agents › MCP server (WinUI/Components/Settings/ViewModels/SettingsViewModel.Mcp.cs;
docs/mcp-tokens/PLAN.md): the tokens that say what agents may do with other agents through the tray's own MCP server.
They are drafted like the other pages; a saved one can be copied.

What the page watches: `token_rows`, `has_no_tokens`, `can_edit_token`, `can_copy_token`, `token_note`."""

from __future__ import annotations

import logging

from agents_toolkit.domain import agent_tokens
from agents_toolkit.presentation.settings import tokens_page
from agents_toolkit.presentation.settings.sheets.token_sheet import TokenSheet
from agents_toolkit.presentation.settings.tokens_page import TokenRow
from agents_toolkit.presentation.settings.vm_sheets import SheetsPart
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import AgentToken

_log = logging.getLogger(__name__)


class McpPart(SheetsPart):
    _token_rows: tuple[TokenRow, ...]
    _token_note: str
    _selected_token: str | None

    def _init_mcp(self) -> None:
        self._token_rows = ()
        self._token_note = ""
        self._selected_token = None

    @property
    def token_rows(self) -> tuple[TokenRow, ...]:
        return self._token_rows

    @property
    def has_no_tokens(self) -> bool:
        return len(self._shown_tokens) == 0

    @property
    def can_edit_token(self) -> bool:
        return self._shown_token is not None

    @property
    def can_copy_token(self) -> bool:
        """A token has a text to copy once it is saved."""
        token = self._shown_token
        return (
            token is not None
            and self._config is not None
            and agent_tokens.find(self._config.agent_tokens, token.id) is not None
        )

    @property
    def token_note(self) -> str:
        """What became of the last copy, until another token is selected or one is changed."""
        return self._token_note

    def add_token(self) -> None:
        self._open_token_sheet(tokens_page.new(self._shown_tokens, self._t))

    def edit_token(self, token_id: str | None = None) -> None:
        """✎ (the selected one) or a double click on a row."""
        if token_id is not None:
            self.select_token(token_id)
        token = self._shown_token
        if token is not None:
            self._open_token_sheet(token)

    def remove_token(self) -> None:
        token = self._shown_token
        if token is not None:
            self._change_tokens(agent_tokens.without(self._shown_tokens, token.id))

    def select_token(self, token_id: str) -> None:
        self._selected_token = token_id
        self._set("token_note", "")
        self._show_mcp()

    def copy_token(self) -> None:
        start(self.copy_token_async(entry=False), _log, "copying a token")

    def copy_token_entry(self) -> None:
        """The whole entry as JSON, for another program's MCP settings."""
        start(self.copy_token_async(entry=True), _log, "copying a token's entry")

    async def copy_token_async(self, *, entry: bool) -> None:
        token = self._shown_token
        if token is None or not self.can_copy_token:
            return
        copied = await self._actions.copy_token(token.id, entry)
        self._set("token_note", self._t.token_copied if copied else self._t.token_not_copied)

    @property
    def _shown_tokens(self) -> tuple[AgentToken, ...]:
        """The tokens as the page shows them: drafted, else saved."""
        if self._draft.agent_tokens is not None:
            return self._draft.agent_tokens
        return self._config.agent_tokens if self._config is not None else ()

    @property
    def _shown_token(self) -> AgentToken | None:
        return agent_tokens.find(self._shown_tokens, self._selected_token)

    def _open_token_sheet(self, token: AgentToken) -> None:
        self._open_sheet(
            TokenSheet(self._t, token, self._shown_tokens, tokens_page.local(self._tiles), self._keep_token)
        )

    def _keep_token(self, token: AgentToken) -> None:
        self._selected_token = token.id
        self._change_tokens(agent_tokens.with_token(self._shown_tokens, token))

    def _change_tokens(self, tokens: tuple[AgentToken, ...]) -> None:
        self._set("token_note", "")
        self._change(self._with_draft(agent_tokens=tokens))

    def _show_mcp(self) -> None:
        self._set("token_rows", tokens_page.rows(self._shown_tokens, self._selected_token, self._tiles, self._t))
        self.changed("has_no_tokens", "can_edit_token", "can_copy_token")

    def _forget_mcp(self) -> None:
        """The settings closed: no token is selected when they open again."""
        self._selected_token = None
        self._set("token_note", "")
