# Settings

The settings window: opening and closing, the tree, breadcrumbs, the search,
the draft (OK / Cancel / Apply) and the pages not covered elsewhere: Language, Tiles, System, Folders,
Session history. Agents › Subscriptions is in [04-subscriptions.md](04-subscriptions.md),
Agents › Installations in [07-installations.md](07-installations.md), Agents › Configurations in
[08-launch-configurations.md](08-launch-configurations.md).

On macOS the settings open in a window of their own, as on Windows (SET-54); the session history stays inside the
card. There is no Terminal page and no Keyboard shortcuts page.

## Opening and closing

### SET-01 · "Settings…" in the tray menu opens the settings
`P1` · `safe`

**Needs:** the app running, the card closed.

1. Right-click (or Control-click) the menu-bar icon, choose **Settings…**.

**Expect:**
- A window titled **Settings** opens, about 1040 × 700, centred on the screen (SET-54).
- The card is hidden; the caret is in the **Search settings** box.
- On the left the search box and the tree, on the right the page under its breadcrumbs, at the bottom **OK**, **Cancel**,
  **Apply** (Apply greyed out).

### SET-02 · The gear in the card's footer opens the settings
`P2` · `safe`

1. Open the card. Click the gear in its footer.

**Expect:**
- The settings open as in SET-01, and the card hides.

### SET-54 · The settings open in a window of their own
`P1` · `safe`

**Needs:** the app running, the card closed.

1. Open the card; click the gear in its footer.
2. Look at the window: its title bar, its buttons, its place. Read `<data>/logs/app-*.log`. Look at the Dock.
3. With Agents Toolkit the front app, press Cmd+W. Open the settings again; press Esc. Open them again; click the close
   button (the red one at the top left).

**Expect:**
- Step 1: the card hides and a window opens, centred on the screen, 1040 × 700 points; `app-*.log` has
  `panel window: shown, settings <frame> (AppKit)`.
- A normal macOS title bar reading **Settings**, with only the close button: no minimise and no zoom button. The app
  draws no header of its own inside the window (no second **Settings** title, no ×).
- No Dock icon appears; the card stays hidden.
- Step 3: Cmd+W, Esc and the close button each close the window, dropping any draft (SET-08); the app keeps running
  and the menu-bar icon opens the card as before.

### SET-03 · "Settings…" while the settings are open brings them forward
`P3` · `safe`

**Needs:** the settings window open, a change made on any page (Apply enabled), another app's window in front of it.

1. Choose **Settings…** in the menu-bar icon's menu again.
2. Bring the other app's window in front again; open the card and click the gear.

**Expect:**
- Each time the same window comes to the front (no second window); the page and the change are kept (Apply still
  enabled).

### SET-04 · Menu entries open the settings on their page
`P2` · `safe`

**Needs:** a subscription tile, the session history with at least one folder tab.

1. In the card open the view menu (the button next to **+**), choose **Tile settings…**.
2. Close the settings. Right-click a tile, choose **Configuration ▸ Edit configurations…**.
3. Close the settings. Open **History** (in the card), right-click a folder tab, choose **History settings…**.

**Expect:**
- Step 1 opens the settings on **Tiles**, step 2 on **Configurations**, step 3 on **Session history**, each time in
  the settings window.
- The breadcrumbs name the page each time (for step 2 **Agents › Configurations**).

### SET-05 · The settings remember the page, not the rest
`P3` · `config`

1. Open the settings, go to **Folders**, change the radio (Apply enabled), type `term` into the search box.
2. Close the settings with **Cancel**. Open them again.

**Expect:**
- They open on the page shown last; the search box is empty and every page is back.
- The change is gone (the saved radio is checked, Apply greyed out); **Back** is greyed out (the page history is new).

### SET-07 · Esc closes a list first, then an edit, then the window
`P2` · `config`

**Needs:** a change drafted on **Folders** (Apply enabled).

1. Go to **Language**, open the language select. Press Esc.
2. Go to **Agents › Subscriptions**, double-click a subscription's name (it becomes a text box). Press Esc.
3. Press Esc again.

**Expect:**
- Step 1 closes only the list; the window stays.
- Step 2 ends the rename with the old name; the window stays.
- Step 3 closes the window; reopened, the Folders change is gone (Esc drops the draft like Cancel).

### SET-08 · The title bar's close button drops the draft
`P2` · `config`

1. Make a change on **Tiles** (Apply enabled). Close the window with the close button of its title bar.
2. Open the settings again.

**Expect:**
- The change is not saved: `general_settings` in `<data>/settings.db` is as before
  (`sqlite3 "<data>/settings.db" "select * from general_settings"`), the page shows the saved choice.

## Pages, breadcrumbs, back and forward

### SET-10 · The pages this OS offers
`P1` · `safe`

1. Open the settings and read the tree.

**Expect:**
- The tree, in this order: **Appearance & Behavior** (Language, Tiles, System), **Agents** (Subscriptions, Installations,
  Configurations), **Launch** (Folders), **Session history**. There is no Terminal and no Keyboard shortcuts page.
- Each page opens with a click and shows its title in the breadcrumbs.

### SET-11 · Sections open, close and list their pages
`P2` · `safe`

1. Click the chevron of **Agents**. Click it again.
2. Click the title **Launch** (not the chevron).
3. Click the link **Folders** on that page.

**Expect:**
- Step 1 hides Subscriptions, Installations and Configurations, then shows them again.
- Step 2 shows the section's own page: a link to **Folders**; the breadcrumbs say **Launch**.
- Step 3 opens Folders; the breadcrumbs say **Launch › Folders**.

### SET-12 · Breadcrumbs lead to the section
`P2` · `safe`

1. Open **Installations**. Read the breadcrumbs. Click **Agents** in them.
2. Click the link **Configurations** on the section page.

**Expect:**
- The breadcrumbs read **Agents › Installations**.
- **Agents** shows a page of links: Subscriptions, Installations, Configurations; the link opens Configurations.

### SET-13 · Back and Forward walk the pages shown
`P2` · `safe`

1. Open the settings. Visit **Language**, then **Tiles**, then **System Settings**.
2. Click **Back** (←) twice, then **Forward** (→) once.
3. Click **Folders**.

**Expect:**
- After step 2 the page is Tiles; Forward is enabled.
- After step 3 Forward is greyed out (a new page clears it); Back leads to Tiles.
- At the first page shown Back is greyed out.

## Search

### SET-14 · The search keeps pages with a hit and marks it
`P1` · `safe`

1. Open the settings on **Language**. Type `freeze`.

**Expect:**
- Only **Installations** is left in the tree, under **Agents**, and it is selected (Language had no hit).
- On the page the **Updates** title has the accent area behind it; the page is shown whole.

### SET-15 · Either language finds a setting, whatever the interface shows
`P2` · `safe`

**Needs:** interface language English.

1. Type `заморозить`. Clear it. Type `папка данных`.

**Expect:**
- `заморозить` leaves **Installations** (Installations and Updates marked); `папка данных` leaves **System Settings** with **Data folder** marked.

### SET-16 · Case and ё / е do not matter
`P3` · `safe`

1. Type `ЗАКРЕПЛЕННОЙ` (е, upper case). Then `закреплённой` (ё).

**Expect:**
- Both leave **Session history**, its folders section marked (the help text holds "закреплённой").

### SET-17 · Every word must be in one entry
`P2` · `safe`

1. Type `language english`. Then `language freeze`.

**Expect:**
- `language english` leaves **Language** (Language marked).
- `language freeze` leaves nothing: the page area says **Nothing found**, the tree is empty.

### SET-18 · The page changes only when it has no hit
`P2` · `safe`

1. Open **Tiles**. Type `colour`.
2. Clear the box. Open **Language**. Type `colour`.

**Expect:**
- Step 1: Tiles stays selected (its tiles section is marked).
- Step 2: the selection moves to Tiles, the first page with a hit.

### SET-19 · Clearing the search brings every page back
`P2` · `safe`

1. Type `nothing-matches-this`, then clear the box.

**Expect:**
- **Nothing found** shows while the text is there; after clearing, every page is back and nothing is marked.
- Sections closed before the search are closed again.

### SET-20 · Section words find a whole section
`P3` · `safe`

1. Type `look`. Then `general`.

**Expect:**
- `look` (a word of Appearance & Behavior) leaves Language, Tiles and System under their section.
- `general` leaves **System Settings** only.

### SET-21 · Subscription names are searched
`P3` · `safe`

**Needs:** a subscription named `Work`.

1. Type `work`.

**Expect:**
- `work` leaves **Subscriptions** and **Tiles**; the `Work` rows are marked on both.

## Draft: OK, Cancel, Apply

### SET-22 · Apply is enabled only while something differs from the saved settings
`P2` · `safe`

1. Open **Tiles**. Note the checked view radio. Check another one.
2. Check the noted radio again.

**Expect:**
- Step 1 enables **Apply**; step 2 greys it out again (a change back to the saved value leaves the draft).

### SET-23 · OK saves every drafted page at once and closes
`P1` · `config`

1. On **Tiles** check **Icons**. On **Folders** check **Always this folder**.
2. Click **OK**.

**Expect:**
- The settings close; the card shows the subscriptions as icons and a pin on the launch line.
- `general_settings.subscription_view` is `icons` and `pinned_folder` is the folder the radio named
  (`sqlite3 "<data>/settings.db" "select subscription_view, pinned_folder from general_settings"`).

### SET-24 · Apply saves and stays open
`P2` · `config`

1. On **Tiles** check **List**. Click **Apply**.

**Expect:**
- The settings stay open; Apply greys out; `general_settings.subscription_view` is `list`; the card shows the list.

### SET-25 · Cancel drops every drafted page
`P1` · `config`

1. Note the output of `sqlite3 "<data>/settings.db" ".dump general_settings" ".dump history_folders"`. On **Tiles** check another view; on **Session history** tick a folder's **Pinned**.
2. Click **Cancel**. Open the settings again.

**Expect:**
- The same query prints the same output; both pages show the saved choices; Apply is greyed out.

### SET-26 · What the draft holds and what acts at once
`P3` · `config` `agent`

**Needs:** a Claude subscription besides the main one.

1. On **Agents › Subscriptions** rename the subscription (✎, type a new name in its sheet, **Save**).
2. On **Tiles** check another view (Apply enabled). Click **Cancel**.

**Expect:**
- The new name is kept after Cancel (`accounts.name` in `<data>/settings.db` and the card show it): adding, renaming, removing and signing in
  act at once, like **Switch version…**, **Switch back** and **Keep** on Installations.
- The view change is gone. Drafted are: language, the default subscription, the folder,
  the view, the tiles, the history folders, the Installations choices (install, freeze) and the configurations.

### SET-27 · A change made from the card meanwhile is not undone by the draft
`P3` · `config`

**Needs:** two tiles shown.

1. Open the settings on **Tiles**; give tile A a background (drafted). Leave the settings open.
2. In the card right-click tile B, choose **Hide tile**.
3. In the settings click **Apply**.

**Expect:**
- Tile A has its background and tile B stays hidden: `tile_looks` holds both rows (`select account_id, hidden, color from tile_looks`).

## Language

### SET-28 · The language is drafted and switches everything on OK
`P2` · `config`

1. On **Language** pick **Русский** in the **Language:** select. Look at the card and the tray menu.
2. Click **OK**. Look again. Then switch back to **English** the same way.

**Expect:**
- Before OK nothing changes but the select.
- After OK the settings, the card and the tray menu are in Russian; `general_settings.language` is `ru`.
- Switching back restores English and `language` `en`.

## Tiles

### SET-29 · The view select
`P2` · `config`

**Needs:** three to four subscriptions.

1. On **Tiles** open the view select. Choose **Icons**, **Apply**; **List**, **Apply**; **By their number**, **Apply**.

**Expect:**
- The select is labelled **The card shows subscriptions:** (macOS: under the title **How the card shows subscriptions**);
  its tooltip explains **By their number**: "tiles up to 4, icons up to 16, then the list".
- The card follows each choice; `general_settings.subscription_view` is `icons`, then `list`, then NULL.

### SET-30 · The tiles table: shown or hidden
`P2` · `config`

1. Read the table under **Subscription tiles**. Untick **Shown** of one row. Click **OK**.

**Expect:**
- The table lists every subscription with **Shown**, **Name**, **Agent**, **Background**.
- After OK the tile leaves the card; the settings still list it; its sessions are still listed in the card.
- `tile_looks` has a row for that `account_id` with `hidden` 1.

### SET-31 · "Show all" brings every hidden tile back
`P2` · `config`

**Needs:** at least one hidden tile.

1. On **Tiles** click **Show all**. Click **OK**.

**Expect:**
- **Show all** is enabled only while a row is unticked (as drafted); it ticks every row.
- After OK every tile is in the card and no `tile_looks` row has `hidden` 1.

### SET-32 · A tile's background
`P2` · `config`

1. Select a row (click its name). Read the label over the table's rows. Click the **Teal** swatch. Click **OK**.
2. Select the row again, click **No background** (the swatch with ×), **OK**.

**Expect:**
- The label reads `Background of “<name>”:` over **No background** and nine colours; the row's current one is ringed.
- After step 1 the tile's disc is teal and `tile_looks` has the row `<id>|0|teal`; after step 2 the row is gone.
- With no row selected the swatches belong to the first row.

## System

### SET-33 · The data folder
`P2` · `safe`

1. Open **System Settings**. Read **Data folder**. Click **Open**.

**Expect:**
- The help reads "Settings, subscriptions, status-line records and logs." and the path equals `<data>`.
- Finder opens `<data>`.

## Folders

### SET-34 · "Always this folder" pins the default folder
`P2` · `config`

**Needs:** nothing pinned; a last folder (a new agent started in `<work>/site-a`).

1. Open **Folders**. Read both radios. Check **Always this folder**, **OK**.

**Expect:**
- **Last used** is checked, its detail is `<work>/site-a`; **Always this folder** names the current default folder.
- After OK `general_settings.pinned_folder` is that folder; the card's launch line shows it with a pin.

### SET-35 · "Choose folder…" pins another folder
`P2` · `config`

1. On **Folders** click **Choose folder…**, pick `<work>/site-b`, **OK** in the picker. Then click **OK**.
2. Open **Folders**, click **Choose folder…** again and cancel the picker.

**Expect:**
- Step 1 checks **Always this folder** with `<work>/site-b` (drafted), then saves it as `pinned_folder`.
- Cancelling the picker changes nothing (Apply stays greyed out).

### SET-36 · "Last used" unpins
`P2` · `config` `agent`

**Needs:** a pinned folder; `last_folder` = `<work>/site-a`.

1. On **Folders** check **Last used**, **OK**. In the card click **New agent**.

**Expect:**
- `general_settings.pinned_folder` is NULL; the launch line shows `<work>/site-a` without a pin.
- The agent starts in `<work>/site-a`.

## Session history

### SET-38 · The project folders table
`P2` · `config`

**Needs:** finished sessions in `<work>/site-a` and `<work>/site-b`.

1. Open **Session history**. Read the table. Tick **Pinned** of `<work>/site-b`, **OK**. Open **History** in the card.

**Expect:**
- Columns **Pinned**, **Shown**, **Folder**; rows for the pinned, hidden, recent and read folders.
- The `site-b` tab comes right after **All**; `history_folders` has the folder with `kind` `pinned`.

### SET-39 · Hiding a folder from the history
`P2` · `config`

1. Untick **Shown** of `<work>/site-a`, **OK**. Open **History**. Look at **Recent** in the card.
2. Tick **Shown** again, **OK**.

**Expect:**
- Step 1: no `site-a` tab and none of its sessions in the history; `history_folders` has the folder with `kind` `hidden`; Recent still lists them.
- Step 2: the tab and the sessions return; the folder's `hidden` row is gone.

### SET-40 · "Add folder…" offers a folder the history has not read
`P3` · `config`

1. Click **Add folder…**, pick `<work>/folder with spaces` (no sessions there). Close with **Cancel**; reopen the page.
2. Add it again, tick **Pinned**, **OK**.

**Expect:**
- The folder gets a row at once; after step 1 the row is gone (nothing was ticked, nothing saved).
- After step 2 it is in `history_folders` with `kind` `pinned` and keeps its row.

## Apply and sheets

### SET-56 · Apply keeps the new choice on screen
`P2` · `config`

**Needs:** two Claude subscriptions.

1. On **Agents › Subscriptions** choose the other subscription as the default and press **Apply**.
2. Choose the first one again and press **Apply**.

**Expect:**
- After each **Apply** the default stays on the chosen row; the old default never shows again, not even for a moment.
  Apply greys out.
- The card marks the new default.

### SET-57 · A sheet grows when dragged
`P3` · `safe`

**Needs:** the settings window larger than its first size.

1. Open **Agents › Shared toolkit › All changes…** (or any other sheet). Drag the sheet's bottom-right corner down and to the right, then up
   and to the left past where it started.
2. Close the sheet and open it again. Make the settings window smaller.

**Expect:**
- In step 1 the sheet grows with the pointer; it stops at the settings window's size and never gets smaller than it
  opened.
- In step 2 it opens at the dragged size and fits the smaller window. After the app restarts it opens at its first
  size.

### SET-58 · The settings database is encrypted
`P2` · `config`

**Before:** the data folder of 0.13.0 with some settings (its `agents-tray.db`), the app quit.

1. Install this version and start it.
   - Language, subscriptions, launch configurations and pinned folders are as before.
   - `<data>` holds `settings.db`, and `agents-tray.db` with its `-wal` and `-shm` is gone.
2. Open `<data>/settings.db` with `sqlite3`: "file is not a database".
3. `agents-toolkit-cli settings-export <new file>`: the copy opens with `sqlite3` and holds the settings. Delete it.
4. Quit the app, rename the key away (`settings.key`; the item `AgentsToolkit` in Keychain or the key ring), start it.
   - The app starts on defaults, the backend's log says that the key is not available, `settings.db` is unchanged.
5. Quit, put the key back, start: the settings are there again.

### SET-59 · Every page fits the window
`P1`

1. Open the settings and go through every page of the tree without changing the window's size.
2. Switch the language and go through them again.

**Expect:**
- The tree shows every page. No page has a scroll bar: every setting is in sight as the page opens. Only a table with more rows than the window
  holds may scroll, and no setting stands under it.

### SET-60 · Agents › MCP server
`P2` · `config`

1. Open Agents › MCP server; press "+", keep the name, tick a Claude subscription; Add, OK.
2. Look for `agents-toolkit` among the MCP servers of that subscription (`claude mcp list` in a new terminal).
3. Select the token, press "−"; OK.
4. Search the settings for `mcp` and for `token`.

**Expect:**
- Step 1: the table was empty and said so; the page says what a token is and that a server's agents get the rights only
  when you allow it there. In the sheet sending is grey while opening is not ticked, and a token that allows nothing or
  has another one's name cannot be added.
- Step 2: the entry is there; after step 3 it is gone.
- Step 4: the page is among the hits, Launch › Method is not.
