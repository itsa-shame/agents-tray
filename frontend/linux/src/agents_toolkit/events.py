"""C# events for every layer: Event[T] (EventHandler<T>) and Signal (EventHandler with EventArgs.Empty)."""

from __future__ import annotations

import logging
from collections.abc import Callable

_log = logging.getLogger(__name__)

type Unsubscribe = Callable[[], None]


class Event[T]:
    """Handlers connected in order, each called with the value; a failing handler is logged, not raised."""

    def __init__(self) -> None:
        self._handlers: list[Callable[[T], None]] = []

    def connect(self, handler: Callable[[T], None]) -> Unsubscribe:
        self._handlers.append(handler)

        def unsubscribe() -> None:
            if handler in self._handlers:
                self._handlers.remove(handler)

        return unsubscribe

    def emit(self, value: T) -> None:
        for handler in tuple(self._handlers):
            try:
                handler(value)
            except Exception:
                _log.exception("an event handler failed")


class Signal:
    """An event without a value."""

    def __init__(self) -> None:
        self._event = Event[None]()

    def connect(self, handler: Callable[[], None]) -> Unsubscribe:
        return self._event.connect(lambda _: handler())

    def emit(self) -> None:
        self._event.emit(None)
