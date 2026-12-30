"""The question before an agent starts on a server (docs/server-access/PLAN.md; the Windows client's
Components/Machines/ViewModels/ServerAccessViewModel.cs): what of this computer's the server may have for this launch,
each MCP server on its own with a word on those that hold a key, the last answer ticked. Confirm gives the answer; the
shell launches again with it.

What a view shows (fixed for the window's life): t, title, intro, servers, others. Its controls: a choice's toggle(),
confirm(), cancel(). Events: `confirmed` (Event[ServerAccessAnswer]; one with nothing ticked lets the server have
nothing, and the agent starts), `cancelled` (Signal: Cancel; the shell treats the window's close the same)."""

from __future__ import annotations

from agents_toolkit.events import Event, Signal
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import ServerAccessAnswer, ServerAccessOffer

GUIDES = "access-guides"
MEMORY = "access-memory"
SESSIONS = "access-sessions"


class AccessChoice:
    """One thing a server may have, with its box. `name`: its automation name; `detail`: what to know before it is
    ticked, empty for none."""

    def __init__(self, name: str, text: str, detail: str, is_checked: bool) -> None:
        self.name = name
        self.text = text
        self.detail = detail
        self.is_checked = is_checked

    def toggle(self) -> None:
        self.is_checked = not self.is_checked


class ServerAccessViewModel:
    def __init__(self, offer: ServerAccessOffer, machine_name: str, texts: Texts) -> None:
        self.t = texts
        self.title = texts.format_with(texts.access_title, machine_name)
        self.intro = texts.format_with(texts.access_intro, machine_name)
        last = offer.last
        self.servers = tuple(
            AccessChoice(
                f"access-server:{server.name}",
                server.name,
                texts.access_secret if server.has_secrets else "",
                server.name in last.servers,
            )
            for server in offer.servers
        )
        others: list[AccessChoice] = []
        if offer.guides > 0:
            others.append(
                AccessChoice(GUIDES, texts.format_with(texts.access_guides, offer.guides), "", last.guides),
            )
        if offer.memory:
            others.append(AccessChoice(MEMORY, texts.access_memory, texts.access_memory_detail, last.memory))
        if offer.agent_sessions:
            others.append(
                AccessChoice(SESSIONS, texts.access_sessions, texts.access_sessions_detail, last.agent_sessions),
            )
        self.others = tuple(others)
        """The toolkit's texts, the shared memory, opening other agents: those this computer has on."""
        self.confirmed = Event[ServerAccessAnswer]()
        self.cancelled = Signal()

    def answer(self) -> ServerAccessAnswer:
        return ServerAccessAnswer(
            servers=tuple(choice.text for choice in self.servers if choice.is_checked),
            guides=self._is_ticked(GUIDES),
            memory=self._is_ticked(MEMORY),
            agent_sessions=self._is_ticked(SESSIONS),
        )

    def confirm(self) -> None:
        self.confirmed.emit(self.answer())

    def cancel(self) -> None:
        self.cancelled.emit()

    def _is_ticked(self, name: str) -> bool:
        return any(choice.name == name and choice.is_checked for choice in self.others)
