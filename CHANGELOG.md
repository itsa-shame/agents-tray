# Changelog

A version is released per OS (tags `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z`); its notes here cover all three, and
each GitHub release shows its version's section.

## 0.7.0 — 2026-11-28

### Agent versions (Settings → Agents → CLI Control)

- Finds every install of Claude Code, Codex and the Antigravity CLI the agents' documentation describes (native
  installer, npm, bun, Homebrew, WinGet, apt / dnf / apk, Codex's standalone installer, agy's install script) and
  shows how each was installed, its version and its path; PATH marks the one a terminal runs.
- Choose which install the tray starts.
- Switch an install to another version in a terminal that shows the command first (`claude install`, npm, bun,
  WinGet, Codex's installer). The versions come from the npm registry, Codex's releases and the Antigravity CLI's
  manifest. Antigravity builds are downloaded, checked against their hash and swapped, the replaced binary kept so
  going back needs no download.
- Freeze an agent's updates (Claude Code's `DISABLE_AUTOUPDATER`, Codex's update check and its daemon's updater in every
  Codex folder, `AGY_CLI_DISABLE_AUTO_UPDATE` for agy); a frozen agent that moved on anyway is flagged.

### Launch configurations (Settings → Agents → Configurations)

- Named sets of flags and environment variables per agent, like an IDE's run configurations: the agent's known flags
  with descriptions (or any other), checked before use, and the command line they add.
- Ready-made configurations for every agent (Plan, Accept edits, Auto, Remote Control, read-only sandbox, web
  search…); none is used until you pick it.
- A configuration per subscription: a tile shows a mark when it starts with one, its details name it, and its menu,
  the arrow next to "New agent" and the settings change it. New agents and resumes use it.
- The variables the tray sets itself (the subscription's token, `CODEX_HOME`, agy's `SSH_CONNECTION`, the update freeze)
  are listed, marked as lasting only the session.

### Settings

- "Agents" is a section: Subscriptions, CLI Control, Configurations.
- Long select lists scroll and open where there is room; a select's list can be wider than the select.

### CLI

- `agents-tray-cli switch`, `agents-tray-cli versions`, and `run --config <id>`.

## 0.6.0 — 2026-11-28

### Card

- Cut into sections (launch, subscriptions, active sessions, recent, footer), each with its actions in its header,
  on one spacing scale; every text starts and every button ends on the same lines.
- A subscription tile can be hidden (right-click the tile, the view menu, or Settings → Tiles) and given a colour for
  the disc inside its rings. Hidden tiles leave the card only; "Show hidden tiles" in the view menu brings them back.
- More than four tiles turn pages (dots and arrows under them) instead of scrolling; a page slides in.
- Antigravity's model pools stand side by side in a tile's details, so the details no longer leave a gap.
- Resting the pointer on a session shows its card: full title, subscription and state, context bar, prompts, model,
  when it started or was last active, folder. Finished sessions keep the context they ended with.
- Recent: pin a session (the pin on hover) to keep it on top. The resume button is a bar and a play triangle.

### Session history

- Pages of 30, with page numbers.
- Pin a project's tab (it comes right after "All") or hide a folder (it leaves the history with its sessions): right-
  click a tab, or Settings → Session history.
- A click on a session resumes it.

### Settings

- New pages: Tiles (the view; per subscription whether its tile shows and its colour) and Session history (pinned and
  hidden project folders).

### config.json

- New keys: `tiles`, `history`, `pinnedSessions` (see README.md).

## 0.5.0 — 2026-11-27

- Several Codex subscriptions (a Codex folder each, `CODEX_HOME`) and Antigravity subscriptions (`--gemini_dir`), each
  agent with a default subscription. Adding one offers what to copy from the main folder; removing one asks whether to
  keep or delete its folder.
- Settings laid out like an IDE's: a search, a tree of pages, OK / Cancel / Apply, a table of subscriptions per agent,
  a keymap.
- Subscriptions as square tiles, icons in two rows or a searchable list, chosen in the view menu; reaching four or
  sixteen subscriptions switches the view once.
- The card's scroll bar under the tiles is drawn by the app and stays visible.
