# Changelog

A version is released per OS (tags `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z`); its notes here cover all three, and
each GitHub release shows its version's section.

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
