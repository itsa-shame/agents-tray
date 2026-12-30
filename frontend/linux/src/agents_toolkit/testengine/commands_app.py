"""The app as a whole: `hello`, `note`, `exit` (Commands/AppCommands.cs)."""

from __future__ import annotations

import os

from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.engine import PROTOCOL_VERSION, Engine
from agents_toolkit.testengine.journal import JournalEntry, JournalOrigin
from agents_toolkit.testengine.rpc_json import compact
from agents_toolkit.testengine.rpc_params import RpcParams

HOST_OS = "Linux"
"""C#'s Host.Current."""


def register[N](table: CommandTable, engine: Engine[N]) -> None:
    async def hello(_params: RpcParams) -> object:
        app = engine.app
        return compact(
            protocol=PROTOCOL_VERSION,
            pid=os.getpid(),
            os=HOST_OS,
            version=app.version,
            native=engine.options.native,
            artifacts=str(engine.options.artifacts_dir),
            journal=str(engine.journal.file_path),
            started=app.started,
            # The first refresh is applied: tiles, the agents in menus, New agent's subscription.
            loaded=app.started and app.loaded,
            windows=[name for name, _window in engine.driver.tree.windows()],
        )

    async def note(params: RpcParams) -> object:
        entry = JournalEntry(origin=JournalOrigin.ENGINE, kind="note", action=params.string("text"))
        return engine.journal.append(entry).to_json()

    async def exit_app(_params: RpcParams) -> object:
        """Asks the app to quit the way a second start with --exit does: over its own instance channel."""
        engine.journal.append(JournalEntry(origin=JournalOrigin.ENGINE, kind="shell", action="exit"))
        return {"delivered": await engine.app.exit()}

    table.add("hello", hello).add("note", note).add("exit", exit_app)
