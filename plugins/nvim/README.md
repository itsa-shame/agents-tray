# Agents Toolkit Launcher for LazyVim

Starts your coding agents from Agents Toolkit (Claude Code, Codex, Antigravity) in LazyVim: each agent runs in a Snacks
terminal in the bottom panel, the one `<C-/>` opens, beside your shell.

The plugin is a companion to the Agents Toolkit app and does nothing on its own. It is made for LazyVim (Neovim 0.10 or
newer); in plain Neovim or another configuration it stays off. Agents Toolkit installs it and keeps it up to date: in
Agents Toolkit, open **Settings › Launch › Method**, choose LazyVim and install the plugin there. Restart Neovim after the
plugin was installed or updated. Nothing goes into your LazyVim configuration.

## How it works

LazyVim keeps a local connection to the Agents Toolkit app on this computer and tells it which folders are open: the
working folders and the project root LazyVim finds for each tab page, so an agent started for a project lands here even
when the working folder is a subfolder. When Agents Toolkit is not running, LazyVim waits quietly and connects as soon as
it starts.

When you start an agent in Agents Toolkit and its launch method is LazyVim:

1. Agents Toolkit picks a LazyVim that has the agent's folder open, or opens a new terminal window running Neovim in that
   folder.
2. It asks that LazyVim to start the agent. The plugin checks the request: the folder must be open in it, and the
   program must be Agents Toolkit's own command-line tool.
3. The plugin opens the agent as a Snacks terminal in the bottom panel of the folder's tab page, beside the terminals
   already there (its winbar reads `2: Claude`; the shell is 1), and puts the cursor in it.

Later:

- When you click the session in Agents Toolkit, the agent's terminal is shown again and gets the cursor.
- When you stop the session, the agent ends and its terminal closes. If you chose to close the whole window on Stop in
  Agents Toolkit's settings, Neovim then quits (`:qa`), but only when no buffer has unsaved changes; otherwise it stays
  open and tells you why.

## In LazyVim

- An agent that arrives while Neovim shows a message waiting for Enter (or a question, or while you type a command)
  opens once that is answered.
- `q` hides an agent's terminal, as with other Snacks terminals; the agent keeps running. `<C-/>` keeps toggling your
  shell only. Clicking the session in Agents Toolkit, the picker or `<leader>aTt` brings the agent back.
- Keys, in a group of their own under LazyVim's `<leader>a` (AI) group, clear of LazyVim's AI extras:
  - `<leader>aTt`: toggle the agents (hide the ones shown in this tab page, or show the hidden ones);
  - `<leader>aTp`: pick an agent: a Snacks picker with each agent's title, folder and state; `<CR>` shows it, `<C-x>`
    stops it;
  - `<leader>aTl`: the plugin's log.
- The statusline (lualine, right side) shows how many agents run here, with a robot icon, and nothing when none do.
- Options, in `lua/config/autocmds.lua`:
  `require("agents_toolkit").setup({ position = "right", size = 0.4, keys = false, lualine = false })`. `position` is
  Snacks' window position (`"bottom"` by default, `"top"`, `"left"`, `"right"`, `"float"`); `size` is a fraction of the
  editor (default 0.4) or a number of lines or columns. See `:help agents-toolkit-setup`.

## Good to know

- Nothing goes over the network. The connection stays on this computer, and only your user account can use it.
- Agent terminals are never restored by a session, so an agent never starts again by itself.
- Agents Toolkit writes the plugin to Neovim's data folder: the package in
  `site/pack/agents-toolkit/start/agents-toolkit-launcher/` and a small loader, `site/plugin/agents-toolkit-launcher.lua`,
  which lets lazy.nvim load it.
- `:checkhealth agents_toolkit` shows whether LazyVim, Snacks and the connection are there; `:AgentsToolkitLog` shows what the
  plugin did. The help is `:help agents-toolkit`.
