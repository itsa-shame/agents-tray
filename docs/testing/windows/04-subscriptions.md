# Subscriptions (Windows)

The subscriptions section of the card (tiles, icons, list, limit rings, the selected tile's details, the tile and view
menus, "+") and the settings page **Agents › Subscriptions** (add, rename, remove, default). The launch line and
"New agent" are in [03-card.md](03-card.md), the **Tiles** settings page in [06-settings.md](06-settings.md), what a
launch configuration does in [08-launch-configurations.md](08-launch-configurations.md).

Card menus ("+", the view button, a tile's right click, the configuration button in the details) are the app's own,
drawn inside the card at the pointer ([03-card.md](03-card.md), CARD-34); a submenu is written **Background ▸ Teal**:
click **Background ▸**, then **Teal** in the list that replaces the first. The settings open in their own window,
centred on the screen; Esc there first stops a rename or a form, then closes the window.

Limits can be fed without spending quota with the status-line payloads in [09-cli.md](09-cli.md#payloads): a Claude
payload piped into `<cli> statusline` (with `AGENTS_TRAY_ACCOUNT=<id>` in its environment for a subscription besides
the main one) and an Antigravity payload piped into `<cli> statusline --agent antigravity` (counts for the main
Antigravity subscription). Codex limits come only from real Codex sessions.

## Views

### SUB-01 · Tiles while four or fewer subscriptions
`P1` · `safe`

**Needs:** **three agents**; `general_settings.subscription_view` NULL (or no `general_settings` row); nothing hidden. For the last bullet,
a subscription with a 32-character name (rename one in the settings, SUB-35, and put the name back afterwards).

1. Open the card and look at the **Subscriptions** section.

**Expect:**
- Three square tiles in one row, Claude's first, then Codex, then Antigravity, from the left edge with equal gaps
  (four tiles fill the card's width; fewer leave room on the right).
- Each tile: the agent's mark inside two rings, the subscription's name under it ("Main").
- The default tile has a small accent dot before its name; the selected tile has its name in strong text and a short
  accent bar under it.
- The section header shows **Subscriptions**, a view button (tooltip **View**) and "+" (tooltip **Add subscription**).
- Hovering a tile shows its tooltip: name · plan, then the rings' values when there are any.
- A name too long for the tile (32 characters) ends in "…" within the tile; in the selected tile's details it ends in
  "…" too, before the plan, and never runs under the plan or the configuration button; the tooltip shows it whole.

### SUB-02 · Icons for five to sixteen subscriptions, a list for more
`P2` · `config`

**Needs:** 5 to 16 subscriptions in total (Claude folder subscriptions under different names, SUB-43), later **many subscriptions**
(17 or more); `subscription_view` NULL; the app restarted after adding them.

1. Open the card with 5 to 16 subscriptions. Then with 17 or more.

**Expect:**
- 5 to 16: small square icons in two rows, the longer row first (5 → 3 + 2, 9 → 5 + 4), no names; the default's icon has
  an accent dot in its corner, the selected one the accent bar; tooltips name them; the details show under the icons.
- 17 or more: a box **Search subscriptions** over a scrolling list; each line: the agent's mark, the name, the plan
  (and the launch configuration's name when it has one) and the rings' percentages ("41% · 22%", "— · —" without data).
  The default line has the accent dot; a click selects a line (selection fill, strong name); no details are shown.

### SUB-03 · Reaching a limit switches the view once
`P2` · `config`

**Needs:** 5 subscriptions, one of them hidden (SUB-19), so the card shows 4; `general_settings.subscription_view` set to NULL
(`update general_settings set subscription_view = null`, app quit) before the app started; the card shows tiles.

1. View menu → **Show hidden tiles (1)** (or add a fifth subscription, SUB-43). Open the card.
2. Read `general_settings.subscription_view` (`sqlite3 "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" "select subscription_view from general_settings"`;
   `winget install SQLite.SQLite` once).
3. Open the view menu, choose **Tiles**.
4. Wait 15 s, close and reopen the card.

**Expect:**
- After step 1 the card shows icons; `general_settings.subscription_view` is `icons`.
- After step 3 the card shows tiles in pages of four (SUB-06) and keeps them after the refresh and the reopening;
  `subscription_view` is `tiles`.
- Growing past 16 subscriptions while running (from tiles or icons) switches to the list once and saves `list` in `subscription_view`.
- A chosen view survives a restart (tray menu → **Exit**, start again), also with more subscriptions than its limit:
  only growth while the app runs switches it.

### SUB-04 · View menu
`P2` · `config`

**Needs:** **three agents**.

1. Click the view button in the section header.
2. Look at the menu at the pointer, then choose **Icons**.
3. Open the menu again and choose **Tile settings…**.

**Expect:**
- The menu lists **Tiles**, **Icons**, **List** with the current view checked, then **Tile settings…**;
  **Show hidden tiles (n)** appears only while n tiles are hidden (SUB-19).
- Choosing **Icons** shows icons at once and saves `subscription_view` = `icons`; the button's glyph follows the view.
- **Tile settings…** opens the settings on **Appearance & Behavior › Tiles**
  in the settings window.

### SUB-05 · The block keeps its size
`P2` · `config`

**Needs:** subscriptions whose details differ in height (an Antigravity tile with pools, a Claude tile without data).

1. Screenshot the card. Switch the view between **Tiles**, **Icons** and **List**, screenshotting each.
2. In tiles view, click each tile in turn, screenshotting each.

**Expect:**
- The card's height is the same in all screenshots of step 1 and of step 2; nothing below the subscriptions moves.

## Pages and scrolling

### SUB-06 · More than four tiles turn pages
`P2` · `config`

**Needs:** 5 to 8 subscriptions; view **Tiles**; the selected tile on page 1.

1. Open the card. Look under the tiles.
2. Click the right arrow. Click the first dot.
3. Turn to page 2 while the selected tile is on page 1; wait 15 s. Then click a tile on page 2, switch to **Icons** and
   back to **Tiles**.

**Expect:**
- Four tiles per page; under them a dot per page (the current one in the accent) between a left and a right arrow; the
  arrow that cannot go further is dimmed.
- The right arrow shows page 2: the tiles slide in from the right while fading in (about 0.2 s, too quick for
  screenshots: a person or a screen recording checks the motion); the second dot is in the accent. The first dot
  brings page 1 back, sliding in from the left.
- Turning a page does not change the selection or the details.
- Step 3: page 2 stays shown through the refreshes (a refresh never turns the page back); after the view change the
  page holding the selected tile is shown.

### SUB-07 · More than sixteen icons scroll under the app's own scroll bar
`P2` · `config`

**Needs:** **many subscriptions**; view **Icons**.

1. Open the card. Look at the strip under the icons.
2. Drag anywhere on the strip to the right. Click the strip beside the thumb, on the left. Hover the strip.

**Expect:**
- Under the icons a thin track with a thumb, always visible while the icons are wider than the card.
- A drag anywhere on the strip moves the thumb and the icons with the pointer; a click beside the thumb scrolls about
  a page toward the click; the thumb darkens while hovered or dragged.
- With 16 or fewer icons the strip is empty but keeps its height.

### SUB-08 · List search
`P2` · `safe`

**Needs:** view **List** with subscriptions of all three agents, among them a signed-in Claude folder subscription "Work" on the Max plan.

1. Type `work` in **Search subscriptions**. Then `codex`. Then `claude max`. Then `claude plus`. Clear the box.

**Expect:**
- `work`: only lines whose name, agent or plan contains "work" (case ignored).
- `codex`: the Codex subscriptions. `claude max`: Claude subscriptions with the plan "Max" (every word must match).
- `claude plus`: only lines holding both words; none when no Claude plan is "Plus".
- An empty box lists every subscription again.

## Rings and details

### SUB-09 · Limit rings show the windows
`P1` · `config`

**Needs:** **three agents**.

1. Pipe the Claude payload into `<cli> statusline` with the 5-hour window at 41 % and the weekly at 22 %, resets in
   a few hours and days.
2. Open the card, select the Claude "Main" tile, hover it.

**Expect:**
- Outer ring filled about 41 % clockwise from the top, inner ring about 22 %, both in the accent colour, over grey
  tracks.
- Details: **5-hour** · 41% · "resets in 3h 20m", **Weekly** · 22% · "resets in 4d", and "updated <1m ago".
- Tooltip: "Main · <plan>" then "5-hour 41% · Weekly 22%", while the app runs (no restart needed).
- Fed again with a 5-hour reset time in the past, that window reads "reset" instead of "resets in …", and the tooltip
  follows (5-hour 0%).

### SUB-10 · Ring colours: yellow from 80 %, red from 95 %
`P2` · `config`

1. Feed the Claude payload three times, 5-hour window at 79 %, then 80 %, then 95 % (weekly 10 %). Look at the
   tile after each.

**Expect:**
- 79 %: accent. 80 %: yellow. 95 %: red. The inner ring stays in the accent.
- The details' percentage follows the same colour levels.

### SUB-11 · No limit data yet
`P2` · `config`

**Needs:** **clean data** with **three agents** (no status records, no Codex rollouts with limits).

1. Select each tile in turn.

**Expect:**
- Claude and Codex: "No limit data yet. It arrives with the first reply in a session."
- Antigravity: "No limit data yet. It arrives once agy runs with the Agents tray status line (the installer sets it up)."
- The rings show only their grey tracks; no "updated … ago".

### SUB-12 · Antigravity model pools
`P2` · `config`

1. Pipe the Antigravity payload with two model pools (each with a 5-hour and a weekly window, different percentages)
   into `<cli> statusline --agent antigravity`.
2. Select the Antigravity tile, hover it.

**Expect:**
- The details show the pools side by side, each with its name, then each window's label, percentage and the time to
  its reset alone ("1h 32m").
- The outer ring shows the busiest 5-hour window of any pool, the inner the busiest weekly; the tooltip, updated
  while the app runs, gives the plan and names the pool in brackets ("5-hour 63% (<pool>)").

### SUB-13 · Codex's free plan has a monthly window
`P3` · `agent`

**Needs:** a Codex subscription on the free plan with at least one session that got a reply.

1. Select its tile.

**Expect:**
- The inner ring shows the monthly window; the details list **Monthly** with its percentage and reset.

### SUB-14 · Selecting a tile shows its details
`P1` · `safe`

**Needs:** **three agents**.

1. Click the Codex tile. Then the Antigravity tile. Then Claude's.

**Expect:**
- The accent bar and the strong name move to the clicked tile; its details replace the previous ones.
- The launch line names the selected tile ("Codex · Main"), see [03-card.md](03-card.md).
- The card keeps its height.

### SUB-15 · Details content
`P2` · `safe`

**Needs:** **second Claude subscription** "Work"; Claude "Main" is the default.

1. Select "Main". Then "Work".

**Expect:**
- First line: the name in strong text, the plan beside it (for "Work": its plan, or "Not signed in"), then the configuration button
  ("No configuration" or the configuration's name, tooltip `Configuration: <that text>`). A configuration name too
  long for the button ends in "…" there (the tooltip has it whole); the name keeps room beside it.
- "Main" shows **Default** in the accent; "Work" no **Default**. Neither has a remove button: a subscription is
  removed in Settings › Subscriptions (SUB-37).
- Then the limit windows (SUB-09) or the no-data text (SUB-11).

### SUB-16 · The selection survives refreshes; the default is selected at start
`P2` · `config`

**Needs:** **second Claude subscription** "Work"; "Main" is the default.

1. Select "Work". Wait 15 s. Close and reopen the card.
2. Quit and start the app. Open the card.
3. Select "Work", then remove it (SUB-37).

**Expect:**
- Step 1: "Work" stays selected.
- Step 2: the default tile ("Main") is selected.
- Step 3: after the removal the default tile is selected.

### SUB-17 · A tile with a launch configuration
`P2` · `config`

**Needs:** **second Claude subscription** "Work"; Claude's presets present (see [08](08-launch-configurations.md)).

1. Give "Work" the configuration **Plan** through its tile menu (**Configuration ▸ Plan**).
2. Look at the tile, hover it, select it. Switch to **Icons**, then **List**.

**Expect:**
- In tiles view a sliders mark stands before the name; the tooltip's last line is "Configuration: Plan"; the details'
  button reads "Plan".
- Icons show no mark (the tooltip still names it); the list line shows "Plan" after the plan.

## Tile menu and hidden tiles

### SUB-18 · A tile's menu
`P2` · `safe`

**Needs:** **three agents**.

1. Right-click the Codex tile: a menu opens at the pointer.
2. Click **Background ▸**; then click the header row `‹ Background`.

**Expect:**
- **Configuration ▸** (its submenu: see [08](08-launch-configurations.md)), **Hide tile**, **Background ▸**, then
  **Tile settings…**, inside the card.
- **Background ▸** replaces the list with the header row `‹ Background` and **No background**, **Red**, **Orange**,
  **Yellow**, **Green**, **Teal**, **Blue**, **Purple**, **Pink**, **Grey** (the current one checked); the header row
  brings the first list back.
- **Tile settings…** opens the settings on the **Tiles** page.

### SUB-19 · Hide a tile and bring it back
`P2` · `config`

**Needs:** **three agents**; the Codex tile has the background **Teal** (SUB-20).

1. Tile menu of the Codex tile → **Hide tile**.
2. Open the view menu. Open the settings on **Agents › Subscriptions**, agent **Codex**.
3. View menu → **Show hidden tiles (1)**.

**Expect:**
- The Codex tile leaves the card at once; the others close up.
- `tile_looks` has a row `codex`, `hidden` 1, `color` `teal` (`select * from tile_looks`).
- The view menu offers **Show hidden tiles (1)**.
- The settings still list the Codex subscription; Codex sessions still show under **Active sessions**; the tray menu
  still starts Codex.
- Step 3: the tile is back in its place with its teal disc; `tiles.codex` keeps `"color": "teal"` without `hidden`;
  the view menu no longer offers **Show hidden tiles**.

### SUB-20 · Tile background
`P2` · `config`

1. Tile menu of the Claude tile → **Background ▸ Teal**.
2. Switch to **Icons**, then **List**, then back to **Tiles**.
3. Tile menu → **Background ▸ No background**.

**Expect:**
- Step 1: a teal disc fills the tile up to its outer ring, behind the inner ring and the mark; the rings stay readable.
  `tile_looks` has `main` with `color` `teal`. The menu shows **Teal** checked next time.
- Icons show the same disc; a list line shows it behind its mark.
- Step 3: the disc is gone; the `main` row is gone from `tile_looks` (a default look leaves no row).
- Light and dark themes both show the disc at partial strength (see [10-robustness.md](10-robustness.md) for themes).

### SUB-21 · Every tile hidden
`P3` · `config`

**Needs:** **claude only** with one subscription.

1. Tile menu → **Hide tile**.

**Expect:**
- The tile area reads "Every tile is hidden. Bring them back with the button under “+”."
- The launch line names no subscription; **New agent** does nothing.
- The view menu's **Show hidden tiles (1)** brings the tile back.

## Main tiles and "+"

### SUB-22 · Only installed agents have tiles; an installed agent's main tile shows before it is signed in
`P2` · `account` `agent` `system`

**Needs:** Codex installed, `<home>/.codex/auth.json` moved away (back it up), no Codex limit data seen; Claude Code
installed with its native installer.

1. Open the card. Then "+" → **Codex**, sign in in the terminal that opens (the person does this; on a run without
   them, cancel the sign-in and put the moved `auth.json` back instead, and record the step as simulated).
2. Wait up to 15 s with the card open.
3. Quit nothing; rename `<home>\.local\bin\claude.exe` to `claude.exe.off` (Claude Code's `claude.exe` is no longer found). Wait a minute, open the card, click "+",
   open the tray menu. Then rename it back.

**Expect:**
- Before signing in the Codex "Main" tile is there already, and the settings' Codex table reads "Not signed in";
  "+" → **Codex…** → **Next** offers the sign-in (SUB-28). **New agent** on that tile starts `codex`, which asks for
  the sign-in itself.
- After `codex login` finishes (`<home>/.codex/auth.json` exists again) "+" → **Codex…** → **Next** shows the form for
  another subscription instead (SUB-29).
- Step 3: no Claude tile is left, whatever Claude subscriptions exist; "+" still lists every agent, and **Claude…**
  offers to install Claude first (SUB-42); the tray menu's **New agent** starts Codex (with one agent it is a plain command), and the
  Codex tile carries the default mark even when `general_settings.default_agent` is `claude`. Once moved back, the Claude
  tiles return within a minute with their subscriptions.
- The same holds for Antigravity: its main tile shows as soon as `agy` is found, signed in or not.

### SUB-23 · The "+" menu opens the Add subscription window
`P2` · `safe`

**Needs:** **three agents**.

1. Click "+" in the section header. Choose **Claude**. Click **Next**. Click **Cancel**, then "+" → **Claude**, **Next**
   again.

**Expect:**
- A menu at the pointer: **Claude…**, **Codex…**, **Antigravity…** (every agent, installed or not: SUB-41).
- **Claude…** hides the card and opens the window **Add Claude subscription** in the screen's centre: the header
  "1 Machine 2 Subscription", **This computer (<host>)** chosen ("Claude is installed"), **A new server…**, then **Back**
  (greyed), **Next**, **Cancel**.
- **Next** shows the only form Claude has, for a subscription in a folder of its own (SUB-43): its help, **Name**,
  "Copy from Main, the master Claude subscription:" with what the master has (skills and rules ticked), and
  **Add and sign in** at the bottom; **Back** returns to the machine. There is no link to a token form.
- **Cancel** closes the window; opened again, the **Name** box is empty.
- **Codex…** / **Antigravity…**: after **Next**, the main subscription's sign-in while it is not signed in (SUB-28),
  else the form for another subscription (SUB-29).

### SUB-25 · Validation of the name in Claude's folder form
`P2` · `safe`

**Needs:** the window's folder form (SUB-23).

1. Leave **Name** empty, click **Add and sign in**.
2. Name `main`, **Add and sign in**. Then `MAIN`, and the name of an existing Claude subscription in other letters.
3. Type 33 characters into **Name**, click **Add and sign in**.

**Expect:**
- 1: "Enter a name", under the form.
- 2: "This name is already used" (names of one agent compare without case; the main one is "Main").
- 3: a name longer than 32 characters is refused as too long (the box may also stop at 32).
- The window stays open with the form filled; no subscription was added (`select count(*) from accounts` unchanged), no
  terminal opened, no folder made under `<data>\claude`.

### SUB-26 · A setup-token subscription from an earlier version becomes a folder subscription
`P1` · `account` `config`

**Needs:** a data folder from version 0.11.x or earlier that holds a Claude setup-token subscription "Work" (the
default, with a tile colour and a launch method), and the app of this version installed over it. The app is not
running.

1. Start the app. Query `select account_id, name, is_master from accounts` and `pragma table_info(accounts)` in `<data>\agents-tray.db`.
2. Look at the folder `<data>\claude\work` and its `settings.json`.
3. Open the card: select "Work", click **New agent**; sign in with Claude Code's own login. Open the card again.

**Expect:**
- The database is at schema 8: `accounts` has no column `protected_token`; the row `work` keeps its name "Work", is
  still the default, and keeps its tile colour and launch method. The token is dropped, and no copy of it stays: the
  database file is compacted after the migration (a byte search for the old `protected_token` value in `agents-tray.db`
  and `agents-tray.db-wal` finds nothing), and an `accounts.json.imported` left by 0.8.0 has no `protectedToken`.
- At the backend's start `<data>\claude\work` is made, with `settings.json` holding the tray's status line (and the update
  freeze when one is on).
- Before the sign-in the "Work" tile reads "Not signed in"; **New agent** on it starts Claude Code in that folder
  (`CLAUDE_CONFIG_DIR`), which asks to sign in. After the sign-in the tile shows the account's plan.
- The old token stays valid at Anthropic until it expires; the tray no longer has it.

### SUB-27 · An inherited CLAUDE_CODE_OAUTH_TOKEN never reaches a Claude agent
`P2` · `agent`

**Needs:** **second Claude subscription** "Work" (a folder subscription, SUB-43). A throwaway value such as
`CLAUDE_CODE_OAUTH_TOKEN=sk-ant-test` set in the user's environment; the app restarted afterwards.

1. Select "Main", click **New agent**. Note the new `claude` process's id.
2. Select "Work", click **New agent**. Note that process's id.
3. For each process read `<data>\launches\<pid>.json`. Read its environment with Process Explorer (Properties › Environment) and its command line with `Get-CimInstance Win32_Process -Filter "Name='claude.exe'" | Select-Object ProcessId, CommandLine`.

**Expect:**
- Neither process has `CLAUDE_CODE_OAUTH_TOKEN`: an inherited token would replace the subscription's own sign-in, so
  the tray clears it for every Claude launch.
- The "Work" process has `CLAUDE_CONFIG_DIR` pointing at its folder and `AGENTS_TRAY_ACCOUNT=work`; the main one has no
  `CLAUDE_CONFIG_DIR`.
- The launch markers name `main` and `work`; the sessions' rows name "Main" and "Work" (see [05](05-sessions.md)).
- `/exit` both sessions, then remove the variable from the user's environment.

### SUB-28 · "+" signs the main Codex or Antigravity subscription in
`P2` · `account` `agent`

**Needs:** Codex installed but not signed in (as in SUB-22); `<work>/site-b` pinned and `<work>/site-a` the last
folder, so a change of `last_folder` would show.

1. "+" → **Codex…**, **Next**, **Sign in**. Cancel the sign-in (Ctrl+C). Then sign in for real (or put the moved
   `auth.json` back) and watch the window.

**Expect:**
- The step says "Codex is not signed in on this computer yet: this adds its main subscription. …".
- Under it a **Name** box, empty with the hint "Main". With `Work` typed, **Sign in** names the main subscription
  `Work` first (its tile and the settings' table read `Work` afterwards); a name another Codex subscription has
  is refused under the box and no terminal opens; left empty, the name it has stays.
- **Sign in** opens Windows Terminal in the default folder running `codex login` (through
  `<cli> run --agent codex --sign-in`), for the main Codex folder; the window says "Waiting for the sign-in in the
  terminal…", and once the login is there "Codex is signed in on this computer." with **Close**.
- `general_settings.last_folder` does not change (sign-ins do not count).
- For Antigravity (its traces in `<home>/.gemini` moved away, so it has no tile) the terminal runs `agy`; it asks to
  sign in only when agy has no login in the system's credential store, since hiding its folder hides only the tile.
- With the agent not installed, **Next** leads to its install first (SUB-42).

### SUB-29 · "+" opens the form for another subscription once signed in
`P2` · `safe`

**Needs:** **three agents**.

1. "+" → **Codex…**, **Next**. Close the window with **Cancel**. Then "+" → **Antigravity…**, **Next**.

**Expect:**
- The window's Subscription step shows the form for another Codex subscription: its help, **Name**, what to copy from
  the master (only the items it has; skills and rules ticked), **Add and sign in**.
- For Antigravity the same form with the risk to the Google account in the caution colour.

### SUB-41 · Every agent in "+" and the tray menu; the window asks for the machine
`P2` · `safe`

**Needs:** the **claude only** fixture.

1. "+" → **Codex…**. Read the machine step; choose **A new server…**; **Next**; **Back**; **Cancel**.
2. Right-click the tray icon, **Add subscription ▸ Claude…**.

**Expect:**
- "+" lists **Claude…**, **Codex…**, **Antigravity…** whatever is installed. The window's title is
  **Add Codex subscription**.
- The machine step: **This computer (<host>)** chosen, "Codex is not installed: the next step installs it"; **A new
  server…** "A Debian or Ubuntu server set up over SSH, with Codex on it"; a stored server that is not connected shows
  greyed with why (REM-26). The header shows the path: "Machine, Install Codex, Subscription" for this computer,
  "Machine, Server, Host key, Access, Check, Install, Subscription" for a new server.
- **Next** on a new server shows Add machine's Server step under the window's header; **Back** there returns to the
  machine step.
- Step 2: the tray menu's **Add subscription ▸** lists the same three agents; **Claude…** opens **Add Claude
  subscription** with the path "Machine, Subscription".

### SUB-42 · An agent missing here is installed from the window
`P2` · `agent` `net` `system`

**Needs:** the **claude only** fixture; network.

1. "+" → **Codex…**, **Next** (this computer).
2. Read the step; click **Install…**; let the terminal finish.

**Expect:**
- The step **Install Codex**: "Codex is not installed on this computer. …", the methods with the recommended one chosen
  (the same as Settings › Installations offers), and "Opens a terminal running: …" with the command.
- **Install…** opens a terminal that runs `<cli> install --agent codex --method <method>`; the window says
  "Waiting for Codex to appear on this computer…" and, once the agent is found (within a few seconds of the install's
  end), goes on to the subscription: the sign-in (Codex is not signed in yet).
- The card shows Codex's main tile afterwards.

## A Claude subscription in a folder of its own

### SUB-43 · Add a Claude subscription in a folder of its own
`P1` · `account` `agent` `config`

**Needs:** a second Claude account the person signs in with in the browser (a private window keeps the main login).
`~/.claude` holds `CLAUDE.md`, `rules/` and `skills/` (one skill of the user's, and if the account syncs skills from
claude.ai, one with a `.bucket-…` file inside).

1. "+" → **Claude…**, **Next**. Read the form; leave the ticks as they are; Name `Team`, **Add and sign in**.
2. In the terminal that opens, sign in (the browser opens claude.com; the terminal ends with "Login successful.").
3. Open the card; select "Team", **New agent**; in the session run `/status`. Then `/exit`.
4. Read `<data>\claude\team` and `<data>\agents-tray.db` (`select account_id, name, is_master from accounts`).

**Expect:**
- The form: "Copy from Main, the master Claude subscription:" with only what `~/.claude` has; **Skills** and **Rules**
  ticked, the rest (settings, CLAUDE.md, agents, commands, output styles, MCP servers) not.
- **Add and sign in** closes the window and opens a terminal running `<cli> run --account team --sign-in`, which runs
  `claude auth login` with `CLAUDE_CONFIG_DIR` set to the folder; the main login is untouched (`claude auth status` in
  another terminal still names the main account).
- The folder holds `rules/` and `skills/` (without the claude.ai one and without `.trash`), `settings.json` with the
  tray's status line, after the sign-in `.claude.json` with the account and `.credentials.json` (on macOS the
  credentials are in the Keychain instead). No `CLAUDE.md`: it was not ticked.
- The card's "Team" tile shows the plan read from `.claude.json` (`oauthAccount.planDisplayName`); before the sign-in
  it reads "Not signed in".
- The session started on "Team" runs on the second account (`/status`), its row in the card names "Team", and the
  tile gets limits after its first answer. Its process has `CLAUDE_CONFIG_DIR` and no `CLAUDE_CODE_OAUTH_TOKEN`.
- Remote Control works in that session (`/remote-control`).

### SUB-44 · The master of each agent
`P2` · `config`

**Needs:** "Team" (SUB-43), a second folder subscription "Work".

1. Settings › Agents › Subscriptions, agent **Claude**. Select each row in turn and read the toolbar.
2. Select "Team", click **Make master**. Then "+", **Next** in the Add subscription window, read the form's copy line;
   **Cancel**.
3. Remove "Team" (keep its folder).

**Expect:**
- "Main" carries the mark "master"; with it selected **Make master**, **Take from master** and **Give to master** are
  greyed. "Team" and "Work" enable all three: any subscription can be the master.
- Step 2: the mark moves to "Team" (`accounts.is_master` is 1 on `team` only); the form copies "from Team, the master
  Claude subscription".
- Step 3: the mark is back on "Main".

### SUB-45 · Take from the master, give to the master
`P2` · `config`

**Needs:** "Team" (SUB-43); "Main" is the master. In `~/.claude/rules/` add `a.md`; in the Team folder's `rules/` add
`b.md`; in its `skills/` change a skill's `SKILL.md`.

1. Select "Team", click **Take from master**. Read **Choose**, press **Next** and read **Review**. Press **Back**, untick
   **Skills**, **Next**; **Back**, tick it again, **Next**.
2. Click **Sync**. Read the sheet and the folders.
3. Change `a.md` in the Team folder; select "Team", **Give to master**, tick only **Rules**, **Next**, **Sync**.

**Expect:**
- A sheet over the settings: "From Main (master) into Team" with the steps **Choose**, **Review**, **Done**. **Choose**:
  what it does ("Team becomes a copy of Main for the ticked items: what Main lacks is removed from Team…") and the
  agent's items with **Skills** and **Rules** ticked; **Next** waits for the preview. **Review**: the changes
  "added · rules/a.md", "removed · rules/b.md", "replaced · skills/<skill>/SKILL.md". Without **Skills** its line is
  gone; with nothing ticked **Next** is greyed; ticked items that change nothing read "Nothing to change." with **Sync**
  greyed. **Cancel** or Esc closes the sheet with nothing written.
- Step 2: "Done: 3 changes. Backup: <data>\sync-backups\<time>-claude-team"; the Team folder has `a.md`, no
  `b.md`, the master's skill; the backup holds `rules/b.md` and the old `SKILL.md`. The button reads **Close**.
- Step 3: "From Team into Main (master)"; afterwards `~/.claude/rules/a.md` is Team's; the main folder's own
  `settings.json` keeps the tray's status line. A skill synced from claude.ai is never listed or touched.

### SUB-46 · A subscription's browser profile: chosen, opened, and Claude in Chrome on
`P2` · `config` `agent`

**Needs:** "Work" (SUB-43). Google Chrome with two profiles, "Personal" (`Default`) and "Work" (`Profile 2`); in
"Work" the Claude in Chrome extension, signed in with the Work subscription's account.

1. Settings › Agents › Subscriptions, agent type Claude. Select the "Work" row and press ✎.
2. Open **Browser profile** and choose "Google Chrome · Work (Profile 2) · Claude in Chrome". Press **Save**, then **OK**.
3. Open the settings again, open "Work"'s sheet (✎), click **Open browser**; **Cancel**.
4. Select "Work" on the card, click **New agent**. In Claude Code ask it to open a page in the browser.
5. Right-click the "Work" tile: **Open browser**. Open "Main"'s sheet in the settings: its profile is **None**.
6. Open "Work"'s sheet again, click **New profile**.
7. On the card "+" → Claude, add "Team" on this computer; on the next form choose "Google Chrome · Personal
   (Default)", click **Done**.

**Expect:**
- Step 1: the sheet "Subscription Work (Claude)" over the settings: **Name**, **Browser profile** (None), **Open
  browser** greyed, **New profile**, the help (the extension connects to the session of the account it is signed in
  to; Claude Code starts with the browser tools on, `CLAUDE_CODE_ENABLE_CFC`), and **Connect to common memory**. A
  server's subscription's sheet has the name only.
- Step 2: the list holds None, then each profile ("Google Chrome · Personal (Default)", the Work profile marked
  "Claude in Chrome"); after OK `browser_profiles` has `local|work|chrome|Profile 2`.
- Step 3: a Chrome window of the "Work" profile opens.
- Step 4: the agent's process has `CLAUDE_CODE_ENABLE_CFC=1` (Settings › Launch › Configurations lists it under Set
  by the tray, "for a subscription with a browser profile"); the page opens in the "Work" profile's Chrome. "Main"
  starts without the variable.
- Step 5: the tile menu has **Open browser** only for a subscription with a profile.
- Step 6: Chrome opens a new profile `AgentsTray-work` on the extension's store page; the select shows it, drafted
  (**Save** keeps it in the draft, OK saves it; **Cancel** in the sheet drops it). For Codex and Antigravity the help
  says the tray only opens the profile.
- Step 7: after **Add and sign in** the window shows the browser profile form (Close skips it); **Done** saves
  `local|team|chrome|Default` and closes the window. A subscription added on a server closes the window at once.

## Skills, rules and MCP servers across agents

### SUB-47 · Copy to another agent
`P2` · `config`

**Needs:** Claude Code and Codex signed in on this computer. In `~/.claude/`: a skill `skills/review/SKILL.md` whose
frontmatter has `allowed-tools`, a rule `rules/api.md` with `paths: ["src/api/**"]`, `CLAUDE.md`, and in
`~/.claude.json` an HTTP MCP server `docs`. In `~/.codex/`: another `skills/review/SKILL.md`, a skill `own`, and
`AGENTS.md` with a line of your own.

1. Settings › Agents › Subscriptions, agent **Claude**. Read the toolbar with no row selected, then select "Main" and
   click **Copy to another agent…**.
2. Read **Target**, **Next**; read **Choose**, **Next**; read **Review**. Back on **Choose** untick **Skills** and read
   **Review**, then tick it again; tick **Instructions for every project** and read **Review**, then untick it.
3. On **Review** click **Copy**. Read the sheet, `~/.codex/` and `<data>\sync-backups\`.
4. **Close**, then open the sheet for "Main" again and go on to **Review**.

**Expect:**
- **Copy to another agent…** is greyed until a subscription is selected, and stays greyed on a machine with
  subscriptions of one agent only.
- A sheet over the settings: "From Main to a subscription of another agent" with the steps **Target**, **Choose**,
  **Review**, **Done**. **Target**: **Copy into** (Codex's main subscription chosen at once, being the only one; with
  several, **Next** waits for a choice) and what the copy does. **Choose**: the kinds with **Skills**, **Rules** and
  **MCP servers** ticked and **Instructions for every project (CLAUDE.md → AGENTS.md)** not. **Review**: "replaced ·
  skill review" with "Codex does not read: allowed-tools" under it, "added · rule api" with "Codex will read it in
  every session…" under it, "added · MCP server docs". A tick adds or drops its kind's lines; the instructions read
  "replaced · instructions".
- Step 3: "Done: 3 copied. Backup: <data>\sync-backups\<time>-codex-codex". `~/.codex/skills/review/` is Claude's
  skill, unchanged; `skills/own/` is still there; `AGENTS.md` starts with your own line and ends with a block
  between `<!-- rules block: begin -->` and `<!-- rules block: end -->` that holds the rule with "Applies to files
  matching: `src/api/**`"; `config.toml` has `[mcp_servers.docs]` with the address. The backup holds Codex's old
  `skills/review/SKILL.md`. Nothing in `~/.claude/` changed. The button reads **Close**.
- Step 4: "Nothing to change." with **Copy** greyed.
- An MCP server named `ai-memory` is never listed: the tray writes its own into the connected folders (MEM-05).
- A server of the kind `sse` reads "left out · MCP server <name>" with "Codex cannot connect to a server of this
  kind (HTTP + SSE)", and is not written.
- Copying into Claude Code: a skill whose name a skill synced from claude.ai has there reads "left out · skill
  <name>" with "a skill of this name is kept in step with claude.ai there; it stays as it is".

### SUB-48 · A new subscription takes skills, rules and MCP servers from other subscriptions
`P2` · `config`

**Needs:** the folders of SUB-47 before its copy, with a second Claude skill `plan`.

1. Settings › Agents › Subscriptions, agent **Codex**, "+": the Add subscription window opens; **Next**. Read the form.
2. Tick "Main (Claude)" under **Skills, rules and MCP servers from other subscriptions**. Read **Will be copied**.
3. Untick **Connect to common memory**, name it "Work", **Add and sign in**. Read `<data>\codex\work\`.

**Expect:**
- The form lists every subscription of the machine with its agent ("Main (Claude)", "Main (Codex)"), none ticked,
  under the items copied from the master; **Connect to common memory** is ticked. A server's form has no such
  switch and lists that server's subscriptions.
- Step 2: "added · skill plan", "added · skill review", "added · rule api" (with the note of SUB-47), "added · MCP
  server docs". With two sources ticked each line names its source, and an entry both carry is listed once more as
  "left out" with "<the first> has one of the same name, and that one is taken".
- Step 3: `skills/review/` is the master's (Codex's own, copied first: the ticked **Skills** item), `skills/plan/`
  is Claude's; `AGENTS.md` holds the rules block, `config.toml` the server. `accounts.shared_memory` is 0 for
  `work`, and its folder has no `ai-memory` entry while shared memory is on. No backup folder is made.

## Codex and Antigravity forms

### SUB-30 · Add a Codex subscription
`P1` · `account` `agent` `config`

**Needs:** **three agents**; `<home>/.codex` holds `config.toml`, `AGENTS.md` and `skills/` (with a `.system` folder
inside). A fresh Codex has no `AGENTS.md` and maybe no skill of the user's: make a one-line `AGENTS.md` and
`skills/test-skill/SKILL.md` for the case and remove them afterwards (`system`).

1. Open Codex's form (SUB-29). Name `Work`, tick every check box (only **Skills** is ticked at first), click **Add and sign in**.
2. Sign in with the second ChatGPT account in the browser (the person does this).
3. Look at `<data>/codex/work/` and `<home>/.codex/auth.json`.

**Expect:**
- The form lists **Settings (config.toml): model, MCP servers, trusted projects**, **Instructions (AGENTS.md)**,
  **Skills (skills)**, only **Skills** ticked at first (with **Rules** when the master has `rules/`); items the master lacks are not offered.
- After **Add and sign in**: `<data>/codex/work/` holds copies of `config.toml`, `AGENTS.md` and `skills/` without
  `.system`; `accounts` has a row `account_id` `work`, `agent` `codex`; the "Work" tile appears at once with no data.
- A terminal opens running `codex login` for that folder; after the sign-in `<data>/codex/work/auth.json` exists and
  the main `<home>/.codex/auth.json` is unchanged (same time stamp).
- New agents on "Work" run `codex` with `CODEX_HOME=<data>/codex/work`.
- Names are unique per agent only: with a Claude "Work" present the name is accepted and the id becomes `work-2`
  (folder `<data>/codex/work-2`).

### SUB-31 · What the Codex form copies
`P3` · `config` `system`

1. Open Codex's form while the main Codex folder has none of the items (a fresh Codex install, or the items moved
   away for the test and put back afterwards).
2. Open it with all items present and ticked, untick **Skills (skills)**, add `Lean`.

**Expect:**
- 1: "The main Codex folder has nothing to copy: Codex starts with its defaults." and no check boxes (the master is the
  main one here).
- 2: `<data>/codex/lean/` has no `skills/`; the ticked items are copied.

### SUB-32 · Add an Antigravity subscription
`P2` · `account` `agent` `config`

**Needs:** **three agents**; `<home>/.gemini/antigravity-cli/settings.json` and `<home>/.gemini/config/mcp_config.json`
exist and are not empty (agy makes `mcp_config.json` with 0 bytes, and the form offers only items with content: write
`{"mcpServers": {}}` into it for the case and empty it again afterwards).

1. Open Antigravity's form (SUB-29). Read it. Untick **Settings (settings.json)…**, name `Second`,
   **Add and sign in**.
2. Sign in with the second Google account (the person does this). Exit `agy`.

**Expect:**
- The form shows the risk: "Risk to your Google account: Antigravity's terms call access through third-party tools a
  breach…", and the items **Settings (settings.json): trusted folders, model; the status line is set either way** and
  **MCP servers (mcp_config.json)**.
- `<data>/agy/second/antigravity-cli/settings.json` exists anyway and its `statusLine` runs
  `agents-tray-cli statusline --agent antigravity`; `config/mcp_config.json` was copied.
- The terminal runs `agy --gemini_dir=<data>/agy/second` (check the process's command line); after the sign-in
  `<data>/agy/second/antigravity-cli/antigravity-oauth-token` exists.
- The main Antigravity login still works: start the main tile's agent, it is signed in as before.

## Settings › Agents › Subscriptions

### SUB-33 · The page
`P1` · `safe`

**Needs:** **three agents**; **second Claude subscription** "Work".

1. Open the settings (gear in the card's footer), page **Agents › Subscriptions**.
2. Pick each agent in the **Agent:** select.

**Expect:**
- The select lists the installed agents (and any agent with saved subscriptions).
- Under **Subscriptions:** a toolbar "+ − ✎" with the master's and the copy's buttons, and a table with the columns
  **Default**, **Name**, **Plan**; the help
  "The marked one is the default: the tray menu, Resume and the tile selected when the card opens use it."
- Claude: "Main" (its plan or "Signed in") and "Work" (its plan, or "Not signed in"). The default row's radio is checked.
- Selecting "Main" disables "−" (the main one cannot be removed); "Work" enables it. Tooltips: "+" **Add Claude
  subscription** (Codex: **Add Codex subscription**), "−" **Remove**, "✎" **Edit subscription…**.
- Nothing under the table: the page needs no scrolling at the window's first size.
- A Codex not signed in shows an empty table reading "Not signed in".

### SUB-34 · The default goes through OK / Cancel / Apply
`P2` · `config`

**Needs:** as SUB-33; "Main" is the default.

1. Click "Work"'s radio. Look at the card's tiles and at **Apply**.
2. Click **Cancel**. Reopen the page.
3. Click "Work"'s radio, then **Apply**. Then pick agent **Codex**, click the main Codex row's radio, **OK**.

**Expect:**
- Step 1: the radio moves, **Apply** becomes enabled, the card's default dot stays on "Main".
- Step 2: "Main" is still the default.
- Step 3, after **Apply**: `default_accounts` has `claude` → `work`; the dot moves to "Work".
- After **OK**: `general_settings.default_agent` is `codex`, `default_accounts` has `codex` → `codex`; the dot
  moves to Codex's "Main"; the settings close.

### SUB-35 · Rename in the subscription's sheet
`P2` · `config`

**Needs:** as SUB-33.

1. Double-click "Work"'s name: its sheet opens with **Name**, the caret inside, **Save** and **Cancel**.
2. Type `Office`, press Enter.
3. Select "Office", click "✎", type `X`, press Esc.
4. Open "Office"'s sheet, rename it to `main`, **Save**.
5. Rename Claude's "Main" to `Personal`.

**Expect:**
- Steps 1 and 3: the caret is in the box at once: typing reaches it without a click into it first.
- Step 2: Enter saves and the sheet closes; the row and the tile read "Office"; `accounts.name` is `Office` (the id
  stays `work`).
- Step 3: the sheet closes without the rename and the settings window stays open (Esc closed the sheet only).
- Step 4: the sheet shows "This name is already used" and stays open.
- Step 5: the main subscription is renamed (it then shows "Personal" in every language).
- Renaming acts at once, without **Apply**.

### SUB-36 · "+" on the page opens the Add subscription window
`P2` · `account` `config`

1. Agent **Claude**, click "+": the Add subscription window opens for Claude with this computer chosen; **Next** shows
   the same form as the card's "+" (SUB-43): **Name**, the copy line with its ticks, **Add and sign in**, **Cancel**.
2. Check the same validation as SUB-25 (for a new subscription use a name no subscription has, such as `Spare`),
   then add a subscription with **Add and sign in**; close the browser profile's form.
3. With a server stored: choose it in **Machine:** on the page, click "+".

**Expect:**
- Same messages as SUB-25; a valid name adds the row and the tile at once, without **Apply**, and opens the sign-in
  terminal (SUB-43).
- Step 3: the window opens with that server chosen. An agent that is not signed in on the machine shown gets the same
  window, whose last step signs its main subscription in.

## Removing

### SUB-37 · Remove a Claude subscription
`P2` · `config`

**Needs:** **second Claude subscription** "Work" (a folder subscription), made the default (SUB-34).

1. Settings: select "Work", click "−".
2. In the question **Remove “Work”?** click **Cancel**.
3. Click "−" again, leave **Keep its Claude folder** picked, click **Remove**. Add "Work" again (SUB-43) and remove
   it once more with **Delete its folder too (sign-in, history)** picked.

**Expect:**
- The question is the one of SUB-38: the two options (keep the folder, picked; delete it), then **Remove** in the
  accent colour and **Cancel** in one row, every text whole over the card too. After **Cancel** nothing changed.
- After either remove the row, the tile and the `accounts` row are gone; `default_accounts` for `claude` is back to
  `main` (or has no row). Keep leaves `<data>\claude\work` as it was; delete removes it.
- The alert appears over the settings window, not elsewhere.
- The card's details offer no remove: removing is the settings' (the card selects the default tile afterwards).

### SUB-38 · Remove a subscription with a folder of its own: keep or delete its folder
`P2` · `config`

**Needs:** **second Codex subscription** "Work" and a second Antigravity subscription.

1. Remove Codex's "Work" (settings "−"). Look at the options, click **Cancel**.
2. Remove it again with **Keep its Codex folder** picked: **Remove**.
3. Remove the Antigravity one with **Delete its folder too (sign-in, history)** picked: **Remove**.

**Expect:**
- The question **Remove “Work”?** offers **Keep its Codex folder** (Antigravity: **Keep its Antigravity folder**),
  picked, and **Delete its folder too (sign-in, history)**, then **Remove** and **Cancel**; Cancel changes nothing.
- Keep: the subscription is gone, `<data>/codex/work/` stays as it was; adding a Codex subscription named `Work` again
  picks up its sign-in and history (files already in the folder are not overwritten by copies).
- Delete: the subscription is gone and `<data>/agy/<id>/` is deleted; nothing outside it is touched.

### SUB-39 · A folder that cannot be deleted
`P3` · `config`

**Needs:** **second Codex subscription** "Work".

1. Hold a file of `<data>/codex/work/` open so it cannot be deleted (for example a running `codex` started with
   `CODEX_HOME=<data>/codex/work`, or `$f = [IO.File]::Open("<data>\codex\work\auth.json", 'Open', 'Read', 'None')` in
   PowerShell).
2. Remove "Work" with **Delete its folder too (sign-in, history)** picked.

**Expect:**
- The subscription is removed; an alert says "The subscription was removed, but its folder could not be deleted: …"
  with the reason; `app-*.log` records it (`accounts: could not delete the subscription folder`, the error below it).

## The default subscription

### SUB-40 · What the default drives
`P2` · `agent` `config`

**Needs:** **three agents**; **second Claude subscription** "Work" set as default (SUB-34); a finished Claude session.

1. Right-click the tray icon, open **New agent**.
2. Quit and start the app, open the card.
3. In **Recent**, resume a Claude session that ran on "Main" (see [05](05-sessions.md)).

**Expect:**
- The tray menu's **New agent** is a submenu of the installed agents with the default agent in bold; its Claude entry
  starts Claude on "Work" (the launch marker names `work`). With one agent installed it is a plain item.
- At start the "Work" tile is selected.
- The resumed Claude session runs on "Work", the default Claude subscription, whatever subscription it ran on before.
