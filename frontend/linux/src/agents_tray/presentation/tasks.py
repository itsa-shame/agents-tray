"""Fire-and-forget work on the main loop, as C#'s `_ = DoAsync()`, but a failure is logged instead of lost."""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Coroutine
from typing import Any

# The running tasks: asyncio keeps only weak references, so a task nobody holds could be collected half-way.
_running: set[asyncio.Task[Any]] = set()


def spawn(work: Coroutine[Any, Any, Any], logger: logging.Logger, what: str) -> asyncio.Task[Any]:
    """Runs `work` on the running loop; when it fails, `logger` gets the error under `what`."""
    task = asyncio.get_running_loop().create_task(work)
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
