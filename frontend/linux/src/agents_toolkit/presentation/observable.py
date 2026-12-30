"""Change notification for view models, in place of INotifyPropertyChanged (and C# events, from
agents_toolkit.events)."""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.events import Event, Signal, Unsubscribe

__all__ = ["Event", "Observable", "Signal", "Unsubscribe"]


class Observable:
    """A view model whose properties a view watches by name: `changed(name)` tells the handlers of that name."""

    def __init__(self) -> None:
        self._watchers: dict[str, Event[str]] = {}
        self._any = Event[str]()

    def watch(self, name: str, handler: Callable[[], None]) -> Unsubscribe:
        """Calls `handler` after each change of the property `name`."""
        return self._watchers.setdefault(name, Event[str]()).connect(lambda _: handler())

    def watch_all(self, handler: Callable[[str], None]) -> Unsubscribe:
        """Calls `handler` with the name of every property that changes."""
        return self._any.connect(handler)

    def changed(self, *names: str) -> None:
        for name in names:
            watcher = self._watchers.get(name)
            if watcher is not None:
                watcher.emit(name)
            self._any.emit(name)
