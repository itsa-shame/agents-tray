"""Answers the app waits for while the engine drives it (Services/Shell/PendingAnswers.cs): a folder for the picker, a
chord for shortcut recording, a button for a dialog. A request waits until the client answers; an answer that comes
first waits for the next request. Runs on the main loop."""

from __future__ import annotations

import asyncio
from collections import deque


class PendingAnswers[T]:
    def __init__(self) -> None:
        self._queued: deque[T] = deque()
        self._waiting: deque[tuple[asyncio.Future[T], object]] = deque()

    @property
    def waiting(self) -> object | None:
        """What the oldest open request is about (for `pending`), or None when none waits."""
        self._drop_finished()
        return self._waiting[0][1] if self._waiting else None

    def request(self, about: object) -> asyncio.Future[T]:
        """The client's answer to a request described by `about` (one kept from before, at once)."""
        answer: asyncio.Future[T] = asyncio.get_running_loop().create_future()
        if self._queued:
            answer.set_result(self._queued.popleft())
        else:
            self._waiting.append((answer, about))
        return answer

    def answer(self, value: T) -> bool:
        """Answers the oldest open request; with none open, keeps the answer for the next. True when one was open."""
        self._drop_finished()
        if self._waiting:
            open_request, _about = self._waiting.popleft()
            open_request.set_result(value)
            return True
        self._queued.append(value)
        return False

    def cancel_all(self, value: T) -> None:
        """Ends every open request with `value` (a cancelled recording, the engine stopping)."""
        while self._waiting:
            open_request, _about = self._waiting.popleft()
            if not open_request.done():
                open_request.set_result(value)

    def _drop_finished(self) -> None:
        """A request whose waiter was cancelled is no longer open."""
        while self._waiting and self._waiting[0][0].done():
            self._waiting.popleft()
