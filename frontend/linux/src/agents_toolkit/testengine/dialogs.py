"""The app's dialogs journaled, and while the engine drives (no `--ui-test-native`) answered by the client
(`dialog.answer` with a button's text) instead of shown: an alert would wait for a person
(Services/Shell/EngineDialogs.cs). The controller takes it in place of AdwDialogs."""

from __future__ import annotations

from collections.abc import Awaitable, Callable, Sequence

from agents_toolkit.presentation.shell.ports import Dialogs
from agents_toolkit.testengine.journal import ActionJournal, JournalEntry, JournalOrigin
from agents_toolkit.testengine.pending import PendingAnswers


class EngineDialogs:
    def __init__(self, inner: Dialogs, journal: ActionJournal, native: bool) -> None:
        self._inner = inner
        self._journal = journal
        self._native = native
        self.answers = PendingAnswers[str | None]()

    async def alert(self, owner: object, title: str, message: str, cancel: str) -> None:
        async def show() -> str | None:
            await self._inner.alert(owner, title, message, cancel)
            return cancel

        await self._ask("alert", title, message, (cancel,), show)

    async def confirm(self, owner: object, title: str, message: str, accept: str, cancel: str) -> bool:
        async def show() -> str | None:
            return accept if await self._inner.confirm(owner, title, message, accept, cancel) else cancel

        return await self._ask("confirm", title, message, (accept, cancel), show) == accept

    async def choose(
        self,
        owner: object,
        title: str,
        cancel: str,
        destruction: str | None,
        buttons: Sequence[str],
        message: str = "",
    ) -> str | None:
        choices = [*buttons, *((destruction,) if destruction is not None else ()), cancel]

        def show() -> Awaitable[str | None]:
            return self._inner.choose(owner, title, cancel, destruction, buttons, message)

        return await self._ask("choose", title, message, tuple(choices), show)

    def close(self) -> None:
        self.answers.cancel_all(None)

    async def _ask(
        self, kind: str, title: str, message: str, buttons: tuple[str, ...], show: Callable[[], Awaitable[str | None]]
    ) -> str | None:
        about: dict[str, object] = {"dialog": kind, "title": title, "message": message, "buttons": list(buttons)}
        self._journal.append(JournalEntry(origin=JournalOrigin.APP, kind="dialog", action="asked", args=about))
        answer = await show() if self._native else await self.answers.request(about)
        origin = JournalOrigin.USER if self._native else JournalOrigin.ENGINE
        answered: dict[str, object] = {"dialog": kind, "title": title, "button": answer}
        self._journal.append(JournalEntry(origin=origin, kind="dialog", action="answered", args=answered))
        return answer
