# Sessions (Linux)

The card's **Active sessions** and **Recent** sections (detection of every agent's sessions, states, context, the
subscription a session runs on, the session actions, tips, pins, resume) and the session history (`SES` for the card,
`HIS` for the history). Starting agents from the launch line is in [03-card.md](03-card.md), the settings page
**Session history** in [06-settings.md](06-settings.md), resuming with a launch configuration in
[08-launch-configurations.md](08-launch-configurations.md).

New agents and resumes open in the terminal the app picks (Settings → Launch → Terminal, `general_settings.terminal_app`, else
`xdg-terminal-exec`, else `$TERMINAL`, else a known terminal). The history opens in a window of its own, "Search
sessions", centred on the screen by GNOME, with the same GTK-drawn frame as the settings window (HIS-01, SET-54); the
card hides when it opens. Esc closes it. Menus are the app's own, drawn at the pointer inside the card or the history
window ([03-card.md](03-card.md), CARD-34); Esc reaches the history window's menu, not the card's. "Go to window"
works only under Hyprland.

"**New agent** in `<folder>`" means: select the tile, then the arrow next to **New agent** → that folder (or
**Choose folder…**), see [03-card.md](03-card.md). A process's command line, used as evidence below:
`tr '\0' ' ' < /proc/<pid>/cmdline`.
Context and states can be fed with the payloads in [09-cli.md](09-cli.md#payloads) (a Claude payload carrying a live
session's `session_id`, found in `<home>/.claude/sessions/<pid>.json`).

## Active sessions

### SES-01 · A Claude session started from the tray
`P1` · `agent`

**Needs:** **three agents**; no sessions running.

1. Select the Claude tile, start **New agent** in `<work>/site-a`. Send no prompt. Open the card.

**Expect:**
- Within 15 s a row under **Active sessions**: title = the folder's name (or Claude's own derived name), details
  "Claude · no context data yet · idle · site-a", "—" in place of the percentage.
- The section header shows "1"; the title strip reads "1 idle".
- Before, the section read "No active sessions".

### SES-02 · Working, idle and the title after a prompt
`P2` · `agent`

**Needs:** SES-01.

1. Send `hi` in the session and open the card at once (the reply takes 1–2 s, about one refresh); watch it while
   it replies, then after.

**Expect:**
- While replying the details read "working" and the title strip "1 working"; afterwards "idle" again.
- The title becomes Claude's title for the session, else the first line of the prompt (cut at 80 characters with "…").
- After the reply the details show the context as "<used> of <window>" tokens, the percentage on the right and a meter
  under it.

### SES-03 · Sessions started outside the tray count too
`P2` · `agent`

1. In a terminal of your own, `cd <work>/site-b` and run `claude`.

**Expect:**
- A row for it appears like SES-01; its tip names the main subscription ("Claude · Main · idle").

### SES-04 · A session's own name wins
`P2` · `agent`

**Needs:** SES-02.

1. In the session run `/rename Release notes`.

**Expect:**
- The row's title becomes "Release notes" within 15 s and stays through the refreshes and after the next one-word
  prompt (a later prompt spends quota; the shell escape `!echo` goes to the model too in recent Claude Code).

### SES-05 · Context fill and its warning
`P2` · `agent` `config`

**Needs:** a live Claude session.

1. Pipe the Claude payload with that session's `session_id` and the context at 85 % into `<cli> statusline`.

**Expect:**
- The row's percentage reads "85%" and the meter is in the warning colour; at 79 % both are normal again.
- The status line's numbers take precedence over the transcript's estimate.

### SES-06 · A Codex session
`P1` · `agent`

**Needs:** **three agents**.

1. Select the Codex tile, **New agent** in `<work>/site-a`. Open the card before sending a prompt.
2. Send `hi`. Watch while it answers, then after.

**Expect:**
- Step 1: a row titled with the folder's name, details "Codex · no context data yet · idle · site-a" (Codex writes
  its session file only after the first prompt).
- Step 2: the title becomes Codex's own name for the thread when Codex writes one (recent versions name a thread
  after its first prompt, such as "Say hi", in `<CODEX_HOME>/session_index.jsonl`), else the first prompt ("hi");
  "working" while it answers, then "idle"; the context fill appears.
- A Codex row reads "waiting for you" while Codex asks a question (its question tool), and goes on reading "working"
  while Codex asks to approve a command: its session file records no pending approval.

### SES-07 · Codex's /rename
`P3` · `agent`

**Needs:** SES-06.

1. Run `/rename Fix tests` in the Codex session.

**Expect:**
- The title becomes "Fix tests".

### SES-08 · Which Codex subscription a session runs on
`P2` · `agent`

**Needs:** **second Codex subscription** "Work" (folder `<data>/codex/work`).

1. In a terminal of your own run `codex` in `<work>/site-b`. Then, in another,
   `CODEX_HOME=<data>/codex/work codex`. Then one with
   `CODEX_HOME` set to an empty folder outside the data folder. Send `hi` in the first two.
2. Hover each row.

**Expect:**
- The first row names "Main", the second "Work" (in the details, since Codex has two subscriptions, and in the tip).
- The third row is listed with its folder as title and names no subscription.
- The subscription comes from `CODEX_HOME` in the process's environment (`/proc/<pid>/environ`), so two sessions in
  one folder on different subscriptions are told apart.

### SES-09 · An Antigravity session
`P1` · `agent`

**Needs:** **three agents**; the installer set agy's status line (`<home>/.gemini/antigravity-cli/settings.json`).

1. Select the Antigravity tile, **New agent** in `<work>/site-a`. Send `hi`.

**Expect:**
- A row "Antigravity · … · site-a" appears, titled with the folder's name; once agy reports, the context fill shows
  and "working" while it answers, then "idle" (a one-word reply may pass between two refreshes: "working" shows
  longer while agy runs a command).
- The title becomes the conversation's title when agy's status line carries `conversation_title`; agy versions that
  send none (1.5.x) keep the folder's name. Record which.
- A record appears in `<data>/antigravity/`.

### SES-10 · Antigravity waits for an approval
`P2` · `agent`

**Needs:** SES-09.

1. Leave agy's auto mode first (Shift+Tab until its mode line no longer says auto; not saved): auto mode approves
   safe commands without asking. Then send the one-word prompt `whoami`, which makes agy ask to run the command;
   leave the question open.

**Expect:**
- The row reads "waiting for you" with a yellow dot until you answer; the title strip counts it under idle.
- A Claude session reads the same while Claude Code asks a question or for a permission.

### SES-11 · Antigravity without the status line
`P3` · `agent` `system`

1. Remove `statusLine` from `<home>/.gemini/antigravity-cli/settings.json` (back it up). Start `agy` from the tray.
2. Put the file back.

**Expect:**
- The row shows the folder's name, "no context data yet" and "running".

### SES-12 · A Claude session on a token subscription
`P2` · `agent`

**Needs:** **second Claude subscription** "Work".

1. Select "Work", **New agent**, send `hi`. Hover its row.

**Expect:**
- The details end with "Work" (Claude has two subscriptions); the tip reads "Claude · Work · idle".
- `<data>/launches/<pid>.json` names `work`; the status record in `<data>/status/` carries the same subscription.

### SES-13 · A session on a second Antigravity subscription
`P2` · `agent`

**Needs:** **second Antigravity subscription**.

1. Start its agent from its tile, send `hi`. Read the agy process's command line.

**Expect:**
- The row and the tip name that subscription.
- The command line has `--gemini_dir=<data>/agy/<id>`.

### SES-14 · What the details name
`P3` · `agent`

1. With **claude only** start a session. Then with **three agents** and one subscription per agent.

**Expect:**
- With one agent installed the details do not name the agent; with several they start with it.
- The subscription's name appears in the details only when that agent has more than one subscription; the tip always
  names it.

### SES-15 · A click brings the session's terminal forward
`P2` · `agent`

**Needs:** two live sessions from the tray in two terminal windows; another app in front.

1. Click the first session's row.

**Expect:**
- Under Hyprland the session's terminal window gets the focus. On other compositors the alert "Couldn't find the
  window of this session" appears (SES-17).

### SES-16 · Hover actions
`P2` · `agent`

**Needs:** a live session in `<work>/folder with spaces`.

1. Hover its row. Click the folder button.

**Expect:**
- On hover the percentage and meter give way to three buttons: **Go to window**, **Open folder**, **Stop**.
- **Open folder** opens the file manager (`xdg-open`) in `<work>/folder with spaces`.
- **Go to window** does what a click on the row does (SES-15).

### SES-17 · A window that cannot be found
`P3` · `agent`

**Needs:** a Claude session on a compositor other than Hyprland (or under Hyprland, one started over SSH).

1. Click its row.

**Expect:**
- Either its own window comes forward, or the alert "Couldn't find the window of this session" with the session's
  title appears; never another window. `app-*.log` records "focus: pid <pid> not found".

### SES-18 · Stop a session
`P1` · `agent`

**Needs:** a live Claude session running a long shell command (a `!` command such as `! sleep 900`), so that it has
children and grandchildren; note their process ids.

1. Hover its row, click **Stop**. Read the alert, click **Cancel**.
2. Click **Stop** again, then **Stop** in the alert.

**Expect:**
- The alert **Stop session?** reads "“<title>” will be terminated together with its tools. Unsaved work in it is
  lost." After **Cancel** the session runs on.
- After **Stop** the agent and every process under it are gone, the shell command's grandchildren too (check the
  noted ids); the row leaves within 15 s; `app-*.log` has
  "stop: terminated pid <pid> (<session id>) and <n> of <m> processes it started".

### SES-19 · Stop after the session already ended
`P3` · `agent`

1. Click **Stop** on a row, and before confirming end the session yourself (`/exit`). Then confirm.

**Expect:**
- Nothing is killed, no error appears (the process is checked again before the kill, so a reused id is safe).

### SES-20 · A session's tip
`P2` · `agent`

**Needs:** a live Claude session after one reply.

1. Rest the pointer on its row for a second. Move it away.

**Expect:**
- After about half a second a card appears: the full title in strong text; "Claude · Main · idle"; **Context** with
  a bar and "41% · 82k of 200k" (or "no context data yet"); **Model**; **Started** "yyyy-MM-dd HH:mm · 5m ago"; the
  folder.
- Long fields are cut to their lines (on GTK without "…", see the README); the card's own height does not change;
  the tip goes when the pointer leaves.

### SES-21 · The title strip counts every session
`P3` · `agent`

1. Run two Claude sessions and an agy session waiting for an approval; let one Claude session work.

**Expect:**
- The title strip reads "1 working · 2 idle" (waiting and running sessions count as idle); the header shows "3".

## Recent

### SES-22 · Recent lists the newest finished sessions
`P2` · `safe`

**Needs:** **finished sessions**.

1. Open the card.

**Expect:**
- **Recent** lists 5 finished sessions of all agents, newest first: title, then "<agent> · <folder> · 5m ago", a
  history glyph on the left; on the right a resume button (a bar and a play triangle, tooltip **Resume**) and, on
  hover, a pin.
- A running session is not in Recent. With no finished session at all the section and its **History** button are
  absent.

### SES-23 · Resume a Claude session
`P1` · `agent` `config`

**Needs:** **finished sessions**; a finished Claude session from `<work>/site-b`; `lastFolder` is `<work>/site-a`.

1. Click its resume button. Read the new `claude` process's command line.

**Expect:**
- A terminal opens in `<work>/site-b` (the folder the session started in) running `claude --resume <id>`; the
  conversation continues.
- It runs on the default Claude subscription (SUB-40), whatever subscription it ran on before.
- The session moves from **Recent** to **Active sessions**; `lastFolder` stays `<work>/site-a`.

### SES-24 · Resume a Codex session on its own subscription
`P2` · `agent`

**Needs:** a finished Codex session of the **second Codex subscription** "Work".

1. Resume it from **Recent**. Hover the new row.

**Expect:**
- The terminal runs `codex resume <id>` with `CODEX_HOME=<data>/codex/work`; the conversation's history is there.
- The new row and its tip name "Work"; its rollout keeps growing under `<data>/codex/work/sessions/`.

### SES-25 · Resume an Antigravity session
`P2` · `agent`

**Needs:** a finished agy session of the main subscription and one of the **second Antigravity subscription**.

1. Resume each from **Recent**; read the agy processes' command lines.

**Expect:**
- Main: `agy --conversation <id>`; second: also `--gemini_dir=<data>/agy/<id>`. Both continue their conversation.
- Only conversations agy reported through the status line are listed (records are kept 14 days).

### SES-26 · A finished session's tip
`P2` · `safe`

**Needs:** **finished sessions** with prompts.

1. Rest the pointer on a Claude row, a Codex row and an agy row of **Recent**.

**Expect:**
- Each: the full title, agent · subscription, **Context** as it ended, **Model**, **Last active**, the folder.
- **Prompts**: Claude's first and last prompt, Codex's first; none for agy.

### SES-27 · Pin a session to the top of Recent
`P2` · `config`

**Needs:** **finished sessions**.

1. Hover the third row, click its pin (tooltip **Pin to the top of Recent**).
2. Hover it again, click the pin (tooltip **Unpin**).

**Expect:**
- Step 1: it moves to the top, its glyph becomes an accent pin, the list keeps 5 rows; `pinned_sessions`
  (`sqlite3 <data>/settings.db "select * from pinned_sessions order by position"`) holds its row: `session_id`, `position` 0,
  `agent`, `account_id`, `title`, `folder` and `last_activity`.
- Step 2: it goes back among the others by time; its row leaves `pinned_sessions`.

### SES-28 · Pins outlive newer sessions
`P3` · `agent` `config`

**Needs:** SES-27 step 1 done.

1. Finish six new sessions. Pin five more sessions (from the history, HIS-10). Resume the first pinned one.

**Expect:**
- After six new sessions the pin still heads Recent, shown from what it remembers (title, folder, agent).
- With six pins all six are listed (more pins than places make the list longer).
- While the pinned session runs it is absent from Recent; it returns pinned when it ends.

### SES-29 · Resume where the folder is gone
`P3` · `agent`

1. Finish a session in a scratch folder, delete the folder, click its resume button.

**Expect:**
- The alert "Couldn't start the agent" names the folder; no terminal opens.

## Session history

### HIS-01 · Open the history
`P1` · `safe`

**Needs:** **finished sessions**.

1. Click **History** in the **Recent** header.
2. Without clicking into the window, type `s`; press Backspace.
3. Look at the window: its frame, its corners, its buttons, its place. Drag its bottom-right corner inward as far as
   it goes.

**Expect:**
- Step 1: the card hides and a window titled **Search sessions** opens, 720 × 600, centred on the screen by GNOME
  (other desktops: where the compositor puts a new window).
- "Reading sessions…" shows briefly, then the tabs and rows; rows have no resume button (a click on the row resumes,
  HIS-05).
- The frame is drawn by GTK in GNOME's style (client-side), as the settings window's (SET-54): a header bar in the
  page's colour (no line between it and the page) with the title **Search sessions** and the buttons of the desktop's
  button layout (Ubuntu: minimize, maximize, close; plain GNOME: close only); all four corners rounded (12 px), the
  page clipped to them; a shadow around the window. The app draws no header of its own inside the window (no second
  "Search sessions" title, no **Back** button).
- Step 2: the search box has the focus: the letter lands in it at once and the list filters; Backspace brings the
  full list back.
- Step 3: the corner stops at 720 × 600: the window cannot be made smaller than it opened (its minimum size).

### HIS-02 · Search
`P2` · `safe`

**Needs:** HIS-01; sessions with known titles, folders and prompts.

1. Type a word from a title. Then a word only in a Claude session's last prompt. Then `codex`. Then two words of which
   only one matches. Then a title word without its accents or in other case (`cafe` for "Café").
2. Type `zzzz`.

**Expect:**
- Every term must appear in the title, the folder, the prompts (Claude's first and last, Codex's first) or the agent's
  name; case and accents are ignored. Antigravity sessions are found by title, folder and agent only.
- Each keystroke filters at once: the tabs with their counts, the rows and the "1–N of M" line under them follow the
  text (typing, deleting and typing again: HIS-14).
- `zzzz`: "No sessions match"; the tabs show "All 0".

### HIS-03 · Folder tabs
`P2` · `safe`

**Needs:** HIS-01; sessions in `site-a`, `site-b`, `folder with spaces` and two different folders named `site`.

1. Look at the tabs. Hover one. Type a word found only in `site-b`'s sessions. Click the `site-b` tab.

**Expect:**
- "All" first with the number of matches, then pinned folders, then the others by their newest session; each tab
  shows its match count; its tooltip is the full path; the two `site` folders read `<parent>/site`.
- While typing, tabs without matches disappear (a pinned tab and the selected tab stay).
- The selected tab has the accent bar and lists only its folder's sessions.

### HIS-04 · Pages of 30
`P2` · `safe`

**Needs:** more than 90 finished sessions (or fewer, with fewer pages).

1. Look under the results. Click **Next page** twice, then the last page's number. Type a letter.

**Expect:**
- 30 rows per page; "1–30 of <n>" on the left; on the right ‹, page numbers (the first, the last, the current and its
  neighbours, "…" for gaps) and ›; ‹ is disabled on the first page, › on the last.
- Each page change scrolls back to the top; typing returns to page 1. With 30 or fewer matches there is no pager.

### HIS-05 · A click on a row resumes it
`P1` · `agent`

**Needs:** HIS-01.

1. Click a Claude row's title.
2. Open the history again; click another Claude row on its details line, away from the title and the pin.

**Expect:**
- Each time the session resumes as in SES-23 and the history closes (its window goes away).
- The whole row resumes; there is no separate resume (play) button in the window.
- The pin button on a row does not resume; it pins (HIS-10).

### HIS-06 · A tab's menu
`P2` · `safe`

**Needs:** HIS-01.

1. Right-click the `site-a` tab: a menu opens at the pointer, inside the history window. Press Esc.
2. Right-click the `site-a` tab again; click beside the menu. Right-click **All**.

**Expect:**
- Entries: **Pin tab** (or **Unpin tab** when pinned), **Hide folder**, **History settings…**; the menu stays inside
  the window and is drawn like the card's (CARD-34).
- Esc closes only the menu; the history window stays open (a second Esc would close it, HIS-09).
- The click beside it closes only the menu too.
- **All** has no menu.
- **History settings…** opens the settings on **Session history** in the settings window.

### HIS-07 · Pin a tab
`P2` · `config`

**Needs:** HIS-01.

1. Tab menu of `site-b` → **Pin tab**. Type `zzzz`. Close and reopen the history.

**Expect:**
- The tab moves right after "All" with a pin; `history_folders` has a row for `<work>/site-b` with `kind` `pinned`.
- It stays with "0" when nothing matches, and after reopening.
- Its menu now offers **Unpin tab**, which puts it back among the others.

### HIS-08 · Hide a folder
`P2` · `config`

**Needs:** HIS-01; a finished session of `<work>/site-a` is in **Recent**.

1. Tab menu of `site-a` → **Hide folder**.
2. Open the card from the tray icon (it hid when the history opened); look at its **Recent**.

**Expect:**
- The tab and every `site-a` session leave the history; "All"'s count drops; `history.hidden` holds `<work>/site-a`.
- **Recent** still lists the `site-a` session (hiding is the history's only).
- The settings' **Session history** page brings it back ([06](06-settings.md)).

### HIS-09 · Close the history
`P2` · `safe`

**Needs:** HIS-01.

1. Click another app's window; bring the history window back (click it, or pick it in the Activities overview).
2. Press Esc. Open the Activities overview (the Super key; other desktops: their window list) and look for the
   window; leave the overview (Super again).
3. Open the history again and close its window with the close button in its header bar. Look as in step 2.

**Expect:**
- Step 1: the history window stays open when it loses the focus (unlike the card).
- Esc closes the window; so does the close button. Each time it closes completely: the overview shows no window of
  the app left behind (none hidden or minimized), and `pgrep -a agents-toolkit` still lists the one app process.
- The card stays hidden until the tray icon opens it again.

### HIS-10 · Pins and tips in the history
`P2` · `config`

**Needs:** HIS-01.

1. Hover a row: rest the pointer on it, then click its pin.

**Expect:**
- The row's tip is the same as in Recent (SES-26).
- The pin marks the row with an accent pin and puts the session at the top of the card's **Recent**; pinned rows show
  the pin in the history too.

### HIS-11 · The history reads afresh each time
`P3` · `agent`

1. Open the history, type a query, select a tab, close it. Finish a new session. Open the history again.

**Expect:**
- The new session is listed; the query is empty and "All" is selected again.
- Running sessions are never listed; at most 500 finished sessions per agent are read.

### HIS-12 · No finished session, no History button
`P3` · `safe`

**Needs:** **clean data** with no finished session of any agent.

1. Open the card.

**Expect:**
- The **Recent** section and its **History** button are absent.

### HIS-13 · "History" while the history is open brings its window forward
`P3` · `safe`

**Needs:** HIS-01; a word typed into the search box and a folder tab selected; another app's window in front of the
history window.

1. Open the card from the tray icon (GNOME: double-click it); click **History** in the **Recent** header.

**Expect:**
- The same window comes to the front (no second one; on X11 `xwininfo -root -tree | grep -c '"Search sessions"'`
  prints 1) and the card hides.
- The window keeps its state: the typed word, the selected tab and the rows are still there (it is brought forward,
  not reset; never left at "Reading sessions…" or empty).

### HIS-14 · Typing, deleting and typing again keeps the window responsive
`P1` · `safe`

**Needs:** HIS-01, with the sessions listed. Note the app's memory (`ps -o rss= -p $(pgrep -f 'agents-toolkit\.py' | head -1)`, in KB)
and the newest log with its length (`f=$(ls -t <data>/logs/app-*.log | head -1); wc -l < "$f"`).

1. Type `site` one letter at a time. Delete it with Backspace one letter at a time. Type `site` again, then `-a`.
2. Select the box's text (Ctrl+A), delete it, type `codex`; clear the box again.
3. Read the memory again; read the lines `$f` got since the noted length (and any newer `app-*.log`).

**Expect:**
- Every keystroke shows in the box at once and the tabs with their counts, the rows and the "1–N of M" line follow it;
  with the box cleared the full list and "All <n>" are back.
- The window never stops responding (no "not responding" dialog from GNOME), and the app's memory after step 2 is
  within about 100 MB of the noted value. (A build that bound two query boxes to one query hung after the second
  keystroke and grew by gigabytes.)
- The new lines of `app-*.log` hold no `ERR` line and no Python traceback.
