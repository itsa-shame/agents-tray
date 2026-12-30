"""What the settings' view models build on (UI/Common/ObservableObject.cs: Set, SetList; C#'s `_ = DoAsync()`).

`NotifyingModel._set(name, value)` is C#'s `Set(ref _name, value)`: the field `_<name>` takes the value and watchers of
`name` hear of it, only when it changed (tuples compare item by item, as SetList's SequenceEqual).

`start` runs a coroutine as C#'s `_ = DoAsync()` does: synchronously up to its first real suspension, then on the loop.
The view models rely on that (a flag such as "scanning" or "busy" is set before the first await, so a second call in
the same turn sees it), which `presentation.tasks.spawn` does not give: it only schedules the coroutine. A failure is
logged under `what`, as with spawn.
"""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Coroutine
from typing import Any

from agents_toolkit.presentation.observable import Observable

# The running tasks: asyncio keeps only weak references, so a task nobody holds could be collected half-way.
_running: set[asyncio.Task[Any]] = set()


class NotifyingModel(Observable):
    """An Observable whose properties keep their value in `_<name>` and change through `_set`."""

    def _set(self, name: str, value: object) -> bool:
        """The field `_<name>` takes `value`; True (and `changed(name)`) when it differs from the one it had."""
        field = "_" + name
        if getattr(self, field) == value:
            return False
        setattr(self, field, value)
        self.changed(name)
        return True


def start(work: Coroutine[Any, Any, Any], logger: logging.Logger, what: str) -> asyncio.Task[Any]:
    """Runs `work` at once up to its first suspension, the rest on the running loop; a failure goes to `logger`."""
    task: asyncio.Task[Any] = asyncio.Task(work, loop=asyncio.get_running_loop(), eager_start=True)
    _running.add(task)

    def done(finished: asyncio.Task[Any]) -> None:
        _running.discard(finished)
        if finished.cancelled():
            return
        error = finished.exception()
        if error is not None:
            logger.error("%s failed", what, exc_info=error)

    task.add_done_callback(done)
    return task
