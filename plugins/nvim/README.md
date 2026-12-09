# Agents Tray Launcher for Neovim

Starts your coding agents from Agents Tray (Claude Code, Codex, Antigravity) in a terminal docked at the bottom of
Neovim, like an IDE's terminal panel.

The plugin is a companion to the Agents Tray app and does nothing on its own. Agents Tray installs it and keeps it up
to date: in Agents Tray, open **Settings › Launch › Method**, choose Neovim and install the plugin there. Restart
Neovim after the plugin was installed or updated. It needs no setup. It needs Neovim 0.10 or newer.

## How it works

Each Neovim keeps a local connection to the Agents Tray app on this computer and tells it which folders are open: the
working folder and every tab page's. When Agents Tray is not running, Neovim waits quietly and connects as soon as it
starts.

When you start an agent in Agents Tray and its launch method is Neovim:

1. Agents Tray picks a Neovim that has the agent's folder open, or opens a new terminal window running Neovim in that
   folder.
2. It asks that Neovim to start the agent. The plugin checks the request: the folder must be open in this Neovim, and
   the program must be Agents Tray's own command-line tool.
3. The plugin opens a terminal that runs the agent, docked at the bottom of the tab page whose working folder is the
   agent's (across the whole width, 0.4 of the height, like LazyVim's terminal), and puts the cursor in it. A second
   agent there opens beside the first.

Later:

- When you click the session in Agents Tray, the plugin shows its terminal again.
- When you stop the session, the agent ends and its terminal closes. If you chose to close the whole window on Stop in
  Agents Tray's settings, Neovim then quits (`:qa`), but only when no buffer has unsaved changes; otherwise it stays
  open and tells you why.

## Good to know

- Nothing goes over the network. The connection stays on this computer, and only your user account can use it.
- Agent terminals are never restored by a session, so an agent never starts again by itself.
- When an agent ends, its window closes; your other windows and tab pages stay. Closing an agent's window only hides
  it; clicking it in Agents Tray docks it again.
- To dock agents at the right, or give each a tab page of its own, call `setup()` in your config:
  `require("agents_tray").setup({ position = "right", size = 0.4 })`. `position` is `"bottom"` (default), `"right"`
  or `"tab"`; `size` is a fraction of the editor (default 0.4) or a number of lines or columns. See
  `:help agents-tray-setup`.
- Only a Neovim with a user interface connects: not a headless one, and not one started inside another Neovim's
  terminal (such as git's editor while an agent runs).
- Agents Tray writes the plugin to Neovim's data folder: the package in
  `site/pack/agents-tray/start/agents-tray-launcher/` and a small loader, `site/plugin/agents-tray-launcher.lua`,
  which loads it with any plugin manager. lazy.nvim (LazyVim) users need nothing in their config either.
- To see what the plugin did, run `:AgentsTrayLog`; `:checkhealth agents_tray` shows the connection. The help is
  `:help agents-tray`.
