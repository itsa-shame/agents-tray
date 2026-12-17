# Manual test plans

Step-by-step checks of every feature of Agents tray, written so that a person or an agent with computer use
(screenshots, clicks, typing) can run them without knowing the code. The unit tests (`backend/tests/`)
cover the logic; these plans cover what only the running app shows: the tray, the card, the windows, the
terminals it opens, the files it writes and the agents it starts.

The automated counterpart is the end-to-end harness ([harness/](harness/README.md)): Playwright specs that drive a test
build in a sandbox (emulated agents and local install sources follow, see its plan); its tests take these plans' case
ids as tags (`@SES-09`, `@P1`), and `pnpm cases` there lists which cases of a plan they check.

There is one self-contained plan per OS, because the tray, the windows, the terminals, the token store and the
install differ on each:

| Plan | Folder |
|---|---|
| Windows 10/11 | [windows/](windows/README.md) |
| macOS 14+ | [macos/](macos/README.md) |
| Linux (GTK 4, StatusNotifierItem tray) | [linux/](linux/README.md) |

The plans match the next release after **0.7.0** (the *Unreleased* section of `CHANGELOG.md`): the macOS app in
`/Applications` with its card as a panel under the menu-bar icon and its settings in a window of their own, the Linux
tray and card on GNOME, the card's menus drawn by the app on every system, Settings › Agents › Installations (formerly
CLI Control) installing missing agents, "No configuration" and names that end in "…" in the tiles. A run of 0.7.0
itself differs there. When a feature changes, change its cases
in all three plans in the same commit.

Problems a run found and not yet fixed are listed in [KNOWN-ISSUES.md](KNOWN-ISSUES.md), each with its case IDs; a
case that fails because of a listed issue is still recorded as `fail`.

## Files of a plan

Every OS folder has the same files; a feature that an OS lacks is simply absent from its plan.

| File | Area | Prefix |
|---|---|---|
| `README.md` | placeholders, preparation, fixtures and what differs on that OS | — |
| `01-install.md` | archive, install script, update, uninstall, status lines, single instance, start switches | `INS` |
| `02-tray.md` | tray icon and its states, tray menu, language, exit | `TRAY` |
| `03-card.md` | the card: opening, title strip, launch line, "New agent", folders, the card's menus, no agents installed, layout, theme | `CARD` |
| `04-subscriptions.md` | tiles, icons, list, limit rings, details, tile menu, adding / renaming / removing subscriptions | `SUB` |
| `05-sessions.md` | active sessions of all three agents, session actions, tips, Recent, pins, session history | `SES`, `HIS` |
| `06-settings.md` | settings, tree, search, OK / Cancel / Apply, and the pages not covered elsewhere | `SET` |
| `07-installations.md` | Agents › Installations: installs, the tray's install, installing a missing agent, version switch, freeze | `VER` |
| `08-launch-configurations.md` | Agents › Configurations: presets, flags, variables, checks, per subscription, launches | `CFG` |
| `11-launch-methods.md` | Launch › Method: terminals and IDEs, the default and per subscription, tile icons, IDE plugins, launches in IDEs | `LCH` |
| `12-remote-agents.md` | remote agents: Settings › Machines, Add machine, a server's subscriptions and CLIs, tiles and sessions, folders, update, clean; each plan's "Automated" table lists what `e2e/specs/12-remote-agents` covers on that OS | `REM` |
| `13-shared-memory.md` | Agents › Memory: the shared memory's store, a subscription's switch, the import of the agents' own notes | `MEM` |
| `14-shared-toolkit.md` | Agents › Shared toolkit: the first merge and its conflicts, keeping the folders in step, a subscription's box, the Add subscription window's switch; Windows only until the macOS and Linux clients have the page | `KIT` |
| `09-cli.md` | `agents-tray-cli` commands, and the status-line payloads other files use | `CLI` |
| `10-robustness.md` | broken input, missing folders, secrets, environment leaks, performance, language, themes, displays | `ROB` |

**IDs** are shared by the three plans: `CARD-04` is the same feature on every OS. A case that does not apply to an OS
is left out of that plan, its number skipped; a case for one OS only takes a number no other plan uses. A removed
case retires its number; a new case takes the next free one.

## How a case reads

```markdown
### CARD-04 · "New agent" starts the selected tile's agent
`P1` · `agent` `config`

**Needs:** three agents.

1. Open the card. Click the Codex tile.
2. Click **New agent**.

**Expect:**
- A terminal opens in the default folder running `codex`.
- `general_settings.last_folder` in `<data>/agents-tray.db` is that folder.
```

- **Priority**: `P1` smoke — every release, on every OS released; `P2` regression — when the area changed; `P3` edge
  cases and long checks — before a minor version or after a refactor of the area.
- **Effects** — what the case changes; an agent decides from these whether it may run the case alone:

| Tag | Changes | Who may run it |
|---|---|---|
| `safe` | nothing outside the app's own window state | anyone |
| `config` | the data folder (the settings database `agents-tray.db`, `status/`…) | anyone, after the backup in the plan's Preparation |
| `agent` | starts an agent or a terminal; an agent may spend a little quota (send no prompt unless a step says so, then a one-word prompt) | anyone |
| `net` | reads public feeds (npm registry, GitHub, agy manifest, winget-pkgs) or downloads a build | anyone with network |
| `system` | outside the data folder: agent installs and versions, `~/.claude/settings.json`, user environment variables, autostart, Codex `config.toml`, the installed app's files | a person, or an agent with the person's OK for this run; free on a disposable test machine |
| `account` | signs in with a real account or stores a token | a person, or an agent while the person watches and enters secrets themselves |

- **Needs**: the state to reach before step 1; shared states are the plan's [fixtures](windows/README.md#fixtures),
  and the plan README's recipes say how to reach states a fresh machine lacks (prompt history, a missing settings
  file, light/dark without the Settings app). A case that changes shared state (a pin, a subscription, the last
  folder) says what to reset, or which case must run first.
- **Steps** name controls by their visible English text in **bold**. Russian texts are checked in `ROB` cases.
- **Expect**: what must be true afterwards. Every bullet is checked; one failed bullet fails the case. Where a file is
  the evidence, the bullet names it, so an agent can check by reading files instead of reading pixels. Where what the
  app shows depends on the agent's version (Codex naming its threads, the fields agy sends), the bullet says so; the
  run line records the versions.

## Runs

| Run | Cases | When |
|---|---|---|
| Smoke | every `P1` | every release tag, on that OS; after installing a build |
| Area | `P1` + `P2` of the changed files | a change in that area |
| Regression | every `P1` + `P2` | before a release with changes in several areas |
| Full | everything | before a minor version, after a refactor, the first run on a new OS |

Record each run outside the repository (an issue, a note): a run log holds machine data (paths, versions, ids) that
does not belong here. One line per case:

```text
Run: 0.7.0 win-x64, Windows 11 26300, claude 2.1.330, codex 0.172.0, agy 1.5.18, 2026-11-28
CARD-04  pass
SUB-12   fail     tile kept the old name until the card reopened (screenshot 3)
VER-20   skipped  system: no OK for version switches in this run
```

Results: `pass`, `fail` (with what was seen), `blocked` (a need could not be met; say which), `skipped` (with why).

## Rules for an agent running a plan

- Run `system` cases only with the person's OK for this run or on a disposable machine (a VM snapshot made for the
  run); run `account` cases only while the person enters the secrets. Tokens and passwords never appear in
  screenshots, notes or logs.
- Consents belong to the person, never to the agent running the plan: an agent's terms or data-sharing screen
  (agy's first start), a sign-in, macOS's "wants access to control Terminal", an administrator password. Ask the
  person to answer them; a case that cannot go on without one is `blocked`, not accepted on their behalf.
- A case that needs a working session (a reply, "working", limits) needs that agent signed in and past its first-run
  screens (theme, security notes, folder trust; Codex's sandbox question on Windows; agy's terms). Record such a case
  as `blocked` on a machine where they are not done, and note which steps could still be checked.
- Screenshot the card or the window under test, not the whole desktop, unless the desktop belongs to a test machine.
- Send keys only to a window picked by its exact title, and check the foreground window first: one terminal process can
  own several windows, and keys sent to the wrong one land in someone else's session.
- Check a typed line before pressing Enter. Input tools rewrite text: Git Bash turns an argument that starts with `/`
  into a Windows path (`/exit` arrives as `C:/Program Files/Git/exit`) unless `MSYS_NO_PATHCONV=1` is set, and some
  Unicode input paths drop double quotes. A slash command that arrives mangled goes to the agent as a prompt and
  spends quota.
- Close only the terminals a case opened. Stop agent sessions with the agent's own exit (`/exit`, `/quit`, Ctrl+C
  twice) unless the case tests **Stop**. Where that does not work, close the terminal window: Claude Code's
  first-run theme picker ignores Ctrl+C, its sign-in screen needs two presses within about a second (exit code 1).
- A one-word prompt keeps quota use small, but its reply takes 1–2 s, about one refresh of the card. To see
  "working", open the card right after sending and screenshot at once; agy shows it longer while it runs a command.
- Prefer files as evidence (the settings database, `status/`, `logs/app-*.log`, `logs/backend-*.log`, `logs/cli-*.log`) over
  pixels.
- The settings and subscriptions are in `<data>/agents-tray.db` (SQLite; tables in README.md, Settings). Read it with
  `sqlite3` (macOS has it; Windows: `winget install SQLite.SQLite`; Linux: `sudo apt install sqlite3`), e.g.
  `sqlite3 <data>/agents-tray.db "select language, last_folder from general_settings"`; reading while the app runs is
  fine, quit the app before editing rows. A backup of the settings is a copy of `agents-tray.db` taken with the app
  quit. `config.json` and `accounts.json` appear only in the import cases (an update from 0.8.0, renamed `*.imported`).
- Logs: the app writes `<data>/logs/app-yyyyMMdd.log` (its own UI: the card, the menus, shortcuts, focus), its backend
  `<data>/logs/backend-yyyyMMdd.log` (the process the app starts: settings, subscriptions, scans, launches, installs), the
  CLI `<data>/logs/cli-yyyyMMdd.log` (`app-20261202.log`).
  A new file starts every day and when the current one reaches 1 MB (`app-20261202_001.log`, `_002` …); the last 7 of
  each kind are kept. A line reads `<time> <INF|WRN|ERR> <logging class>: <message>`, an exception's stack below it.
  In the plans `app-*.log`, `backend-*.log` and `cli-*.log` mean the newest file of that kind; a search may cover them all. The CLI
  writes to its file the same lines it shows in the terminal (the status line only to the file), and opens the file
  at its first line, so a status-line run that saves its record leaves no file behind.
- After a failed case, write down what was seen and go on; do not fix the app or the data mid-run. Restore from the
  backup only at the end, or when a case's **Needs** cannot be met otherwise.
- The card hides when it loses focus: opening a terminal or a file manager closes it. Reopen it before the next step.
  A click meant to take the focus away lands on whatever is under the pointer: aim at an empty part of the desktop,
  never at a terminal's title bar (its close button ends that session).
- Timing: the card refreshes every 2 s while open and every 10 s while closed. Wait up to 15 s for a session to appear
  or change state before failing a case, counted from the agent's own screen showing (a cold start of npm's Codex on
  a slow machine takes several seconds before its process exists); a session's tip appears after 0.5 s of hover.
- Each plan README ends its recipes with notes for an agent on that OS: which session to run commands from, how keys
  reach the app, what the test machine may change.
