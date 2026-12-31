# Traika Launcher

Starts your coding agents from Traika (Claude Code, Codex, Antigravity) in a terminal tab of this VS Code window.

The extension is a companion to the Traika app and does nothing on its own. Traika installs it and keeps it up
to date: in Traika, open **Settings › Launch › Method**, choose VS Code (or VS Code Insiders, VSCodium or Cursor)
and install the plugin there. It needs no setup in VS Code.

## How it works

Each VS Code window keeps a local connection to the Traika app on this computer and tells it which folders are open
in the window. When Traika is not running, the window waits quietly and connects as soon as it starts.

When you start an agent in Traika and its launch method is VS Code:

1. Traika opens the agent's folder in VS Code.
2. It asks the window with that folder to start the agent. The extension checks the request: the folder must be open
   in this window, and the program must be Traika's own command-line tool.
3. The extension opens a terminal tab that runs the agent, and shows it.

Later:

- When you click the session in Traika, the extension shows its tab again.
- When you stop the session, the agent ends and its tab closes. If you chose to close the whole window on Stop in
  Traika's settings, the extension closes the window too.

## Good to know

- Nothing goes over the network. The connection stays on this computer, and only your user account can use it.
- Agent tabs are never restored after VS Code restarts or a window reloads, so an agent never starts again by itself.
- Workspace trust applies: if you have not trusted the folder yet, VS Code asks before the agent's terminal starts.
- To see what the extension did, open **View › Output** and pick **Traika Launcher**.
