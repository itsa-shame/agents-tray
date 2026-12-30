"""What the commands work with, and the one way an engine action runs (Services/Engine.cs): found, checked, done with
the input recorder quiet, journaled with the control's properties before and after."""

from __future__ import annotations

import contextlib
from collections.abc import Callable, Generator, Mapping

from agents_toolkit.testengine.dialogs import EngineDialogs
from agents_toolkit.testengine.driver import AppPort, UiDriver
from agents_toolkit.testengine.element_props import element_props
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.finder import find
from agents_toolkit.testengine.journal import HIDDEN_TEXT, ActionJournal, JournalEntry, JournalOrigin
from agents_toolkit.testengine.options import EngineOptions
from agents_toolkit.testengine.rpc_params import UiTarget
from agents_toolkit.testengine.shell import EngineShell
from agents_toolkit.testengine.tree import is_shown, path_of

PROTOCOL_VERSION = 1


class Engine[N]:
    def __init__(
        self,
        options: EngineOptions,
        journal: ActionJournal,
        driver: UiDriver[N],
        shell: EngineShell,
        dialogs: EngineDialogs,
        app: AppPort,
    ) -> None:
        self.options = options
        self.journal = journal
        self.driver = driver
        self.shell = shell
        self.dialogs = dialogs
        self.app = app
        self._acting = 0

    @property
    def acting(self) -> bool:
        """The engine is acting: the input recorder journals nothing (the engine writes the fuller entry)."""
        return self._acting > 0

    @contextlib.contextmanager
    def engine_acting(self) -> Generator[None]:
        self._acting += 1
        try:
            yield
        finally:
            self._acting -= 1

    async def act(
        self, target: UiTarget, action: str, args: Mapping[str, object], do: Callable[[N], None]
    ) -> dict[str, object]:
        """Finds the target, refuses a hidden or disabled one, runs `do` on it and journals the action; returns the
        control's properties after it (taken once the main loop has run what the action dispatched)."""
        tree = self.driver.tree
        node = find(tree, target)
        self.ensure_actionable(node, action)
        before = element_props(tree, node)
        with self.engine_acting():
            do(node)
        await self.driver.next_turn()
        after = element_props(tree, node)
        # A password box reports `isEmpty`, never its text: what was typed into it is not journaled either.
        journaled = {**args, "text": HIDDEN_TEXT} if action == "fill" and "isEmpty" in before else args
        self.journal_action(action, journaled, before, after)
        return after

    def ensure_actionable(self, node: N, action: str) -> None:
        tree = self.driver.tree
        if not is_shown(tree, node):
            raise EngineError(RpcErrorCode.NOT_ACTIONABLE, f"Cannot {action} {path_of(tree, node)}: it is hidden.")
        if not tree.facts(node).enabled:
            raise EngineError(RpcErrorCode.NOT_ACTIONABLE, f"Cannot {action} {path_of(tree, node)}: it is disabled.")

    def journal_action(
        self,
        action: str,
        args: Mapping[str, object],
        before: Mapping[str, object] | None,
        after: Mapping[str, object] | None,
        *,
        target: str | None = None,
        element_type: str | None = None,
        window: str | None = None,
    ) -> JournalEntry:
        """An engine action's entry; target, type and window from `before` unless given."""
        known = before or {}
        return self.journal.append(
            JournalEntry(
                origin=JournalOrigin.ENGINE,
                kind="action",
                action=action,
                window=window if window is not None else _text(known.get("window")),
                target=target if target is not None else _text(known.get("path")),
                element_type=element_type if element_type is not None else _text(known.get("type")),
                args=dict(args),
                before=before,
                after=after,
            )
        )


def _text(value: object) -> str | None:
    return value if isinstance(value, str) else None
