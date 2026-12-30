"""The e2e harness's test engine, protocol 1 (frontend/maui/src/AgentsToolkit.TestEngine;
docs/testing/harness/README.md, "Engine protocol" and "Journal").

Only a test build carries this package (`scripts/stage-linux-client.sh --test-engine`); `ui/application.py` starts it
when the app runs with `--ui-test-control <folder>` and the package is there. The engine listens on a Unix socket in
the control folder (JSON-RPC 2.0, a line per message, asyncio on the app's GLib loop), announces itself in
`engine.json`, drives the GTK widgets by their names (the AutomationIds) and journals every action to
`ui-actions.jsonl`.

Plain modules (no gi, tested anywhere): the channel (`rpc_params`, `command_table`, `session`, `server`), the journal,
the pending answers, the menus as data, the models as data, the locator rules (`tree`, `finder`, `tree_dump`,
`element_props`, `wait`), the commands over the `driver.UiDriver` port, and the shell and dialogs the engine stands in
for. `gtk/` holds what reads and drives GTK, and `gtk/hosting.py` puts the engine together.
"""
