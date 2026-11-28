# Settings

The settings panel inside the card: opening and closing, the tabs, breadcrumbs, the search,
the draft (OK / Cancel / Apply) and the pages not covered elsewhere: Language, Tiles, System, Folders,
Session history. Agents › Subscriptions is in [04-subscriptions.md](04-subscriptions.md),
Agents › CLI Control in [07-cli-control.md](07-cli-control.md), Agents › Configurations in
[08-launch-configurations.md](08-launch-configurations.md).

On macOS the settings open inside the card (no window of their own), the pages as tabs above the page; Esc stops an
edit first, then closes the settings (SET-07), and there is no Terminal page and no Keyboard shortcuts page.

## Opening and closing

### SET-01 · "Settings…" in the tray menu opens the settings
`P1` · `safe`

**Needs:** the app running, the card closed.

1. Right-click (or Control-click) the menu-bar icon, choose **Settings…**.

**Expect:**
- The card opens and shows the settings in place of its content: a header **Settings** with × (tooltip **Back**), the
  **Search settings** box, the pages as tabs, the page under its breadcrumbs, and **OK**, **Cancel**, **Apply** (Apply greyed out).

### SET-02 · The gear in the card's footer opens the settings
`P2` · `safe`

1. Open the card. Click the gear in its footer.

**Expect:**
- The settings open as in SET-01.

### SET-04 · Menu entries open the settings on their page
`P2` · `safe`

**Needs:** a subscription tile, the session history with at least one folder tab.

1. In the card open the view menu (the button next to **+**), choose **Tile settings…**.
2. Close the settings. Right-click a tile, choose **Configuration: Edit configurations…** in the list that opens.
3. Close the settings. Open **History**, right-click a folder tab, choose **History settings…**.

**Expect:**
- Step 1 opens the settings on **Tiles**, step 2 on **Configurations**, step 3 on **Session history**.
- The breadcrumbs name the page each time (for step 2 **Agents › Configurations**).

### SET-05 · The settings remember the page, not the rest
`P3` · `config`

1. Open the settings, go to **Folders**, change the radio (Apply enabled), type `term` into the search box.
2. Close the settings with **Cancel**. Open them again.

**Expect:**
- They open on the page shown last; the search box is empty and every page is back.
- The change is gone (the saved radio is checked, Apply greyed out); **Back** is greyed out (the page history is new).

### SET-07 · Esc stops an edit first, then closes the settings
`P2` · `config`

**Needs:** a change drafted on **Folders** (Apply enabled).

1. Go to **Agents › Subscriptions**, double-click a subscription's name (it becomes a text box). Press Esc.
2. Press Esc again. 3. Press Esc once more.

**Expect:**
- Step 1 ends the rename with the old name; the settings stay.
- Step 2 closes the settings like × (SET-09): reopened, the Folders change is gone and `<data>/config.json` is
  unchanged.
- Step 3 hides the card.

### SET-09 · The header's × closes the settings and drops the draft
`P2` · `config`

1. Make a change on **Tiles** (Apply enabled). Click × in the settings header.

**Expect:**
- The card shows its usual content again; `<data>/config.json` is unchanged; reopened, the page shows the saved choice.

## Pages, breadcrumbs, back and forward

### SET-10 · The pages this OS offers
`P1` · `safe`

1. Open the settings and read the tabs.

**Expect:**
- The tabs, in this order: **Language**, **Tiles**, **System**, **Subscriptions**, **CLI Control**, **Configurations**,
  **Folders**, **Session history**. There is no Terminal and no Keyboard shortcuts tab.
- Each page opens with a click and shows its title in the breadcrumbs.

### SET-12 · Breadcrumbs lead to the section
`P2` · `safe`

1. Open **CLI Control**. Read the breadcrumbs. Click **Agents** in them.
2. Click the link **Configurations** on the section page.

**Expect:**
- The breadcrumbs read **Agents › CLI Control**.
- **Agents** shows a page of links: Subscriptions, CLI Control, Configurations; the link opens Configurations.

### SET-13 · Back and Forward walk the pages shown
`P2` · `safe`

1. Open the settings. Visit **Language**, then **Tiles**, then **System**.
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
- Only **CLI Control** is left among the tabs, and it is selected (Language had no hit).
- On the page the **Updates** title has the accent area behind it; the page is shown whole.

### SET-15 · Either language finds a setting, whatever the interface shows
`P2` · `safe`

**Needs:** interface language English.

1. Type `заморозить`. Clear it. Type `папка данных`.

**Expect:**
- `заморозить` leaves **CLI Control** (Installations and Updates marked); `папка данных` leaves **System** with **Data folder** marked.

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
- `language freeze` leaves nothing: the page area says **Nothing found**, no tab is left.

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

### SET-20 · Section words find a whole section
`P3` · `safe`

1. Type `look`. Then `general`.

**Expect:**
- `look` (a word of Appearance & Behavior) leaves Language, Tiles and System.
- `general` leaves **System** only.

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
- `<data>/config.json` has `"subscriptionView": "icons"` and `defaultFolder` set to the folder the radio named.

### SET-24 · Apply saves and stays open
`P2` · `config`

1. On **Tiles** check **List**. Click **Apply**.

**Expect:**
- The settings stay open; Apply greys out; `<data>/config.json` has `"subscriptionView": "list"`; the card shows the list.

### SET-25 · Cancel drops every drafted page
`P1` · `config`

1. Copy `<data>/config.json` aside. On **Tiles** check another view; on **Session history** tick a folder's **Pinned**.
2. Click **Cancel**. Open the settings again.

**Expect:**
- `<data>/config.json` equals the copy; both pages show the saved choices; Apply is greyed out.

### SET-26 · What the draft holds and what acts at once
`P3` · `config` `agent`

**Needs:** a Claude subscription besides the main one.

1. On **Agents › Subscriptions** rename the subscription (✎, type a new name, **Save**).
2. On **Tiles** check another view (Apply enabled). Click **Cancel**.

**Expect:**
- The new name is kept after Cancel (`<data>/accounts.json` and the card show it): adding, renaming, removing and signing in
  act at once, like **Switch…**, **Switch back** and **Keep** on CLI Control.
- The view change is gone. Drafted are: language, the default subscription, the folder,
  the view, the tiles, the history folders, the CLI Control choices (install, freeze) and the configurations.

### SET-27 · A change made from the card meanwhile is not undone by the draft
`P3` · `config`

**Needs:** two tiles shown.

1. Open the settings on **Tiles**; give tile A a background (drafted). Leave the settings open.
2. In the card right-click tile B, choose **Hide tile**.
3. In the settings click **Apply**.

**Expect:**
- Tile A has its background and tile B stays hidden: `<data>/config.json` `tiles` holds both.

## Language

### SET-28 · The language is drafted and switches everything on OK
`P2` · `config`

1. On **Language** pick **Русский** in the **Language:** select. Look at the card and the tray menu.
2. Click **OK**. Look again. Then switch back to **English** the same way.

**Expect:**
- Before OK nothing changes but the select.
- After OK the settings, the card and the tray menu are in Russian; `<data>/config.json` has `"language": "ru"`.
- Switching back restores English and `"language": "en"`.

## Tiles

### SET-29 · The view radios
`P2` · `config`

**Needs:** three to four subscriptions.

1. On **Tiles** read the view section. Check **Icons**, **Apply**; check **List**, **Apply**; check **By their number**, **Apply**.

**Expect:**
- The title reads **How the card shows subscriptions**; **By their number** has the detail "tiles up to 4, icons up to 16,
  then the list".
- The card follows each choice; `subscriptionView` is `icons`, then `list`, then absent from `<data>/config.json`.

### SET-30 · The tiles table: shown or hidden
`P2` · `config`

1. Read the table under **Subscription tiles**. Untick **Shown** of one row. Click **OK**.

**Expect:**
- The table lists every subscription with **Shown**, **Name**, **Agent**, **Background**.
- After OK the tile leaves the card; the settings still list it; its sessions are still listed in the card.
- `<data>/config.json` `tiles` has `"<id>": {"hidden": true}`.

### SET-31 · "Show all" brings every hidden tile back
`P2` · `config`

**Needs:** at least one hidden tile.

1. On **Tiles** click **Show all**. Click **OK**.

**Expect:**
- **Show all** is enabled only while a row is unticked (as drafted); it ticks every row.
- After OK every tile is in the card and no `hidden` is left in `tiles`.

### SET-32 · A tile's background
`P2` · `config`

1. Select a row (click its name). Read the label under the table. Click the **Teal** swatch. Click **OK**.
2. Select the row again, click **No background** (the swatch with ×), **OK**.

**Expect:**
- The label reads `Background of “<name>”:` over **No background** and nine colours; the row's current one is ringed.
- After step 1 the tile's disc is teal and `tiles` has `"<id>": {"color": "teal"}`; after step 2 the key is gone.
- With no row selected the swatches belong to the first row.

## System

### SET-33 · The data folder
`P2` · `safe`

1. Open **System**. Read **Data folder**. Click **Open**.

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
- After OK `<data>/config.json` has `defaultFolder` = that folder; the card's launch line shows it with a pin.

### SET-35 · "Choose folder…" pins another folder
`P2` · `config`

1. On **Folders** click **Choose folder…**, pick `<work>/site-b`, **OK** in the picker. Then click **OK**.
2. Open **Folders**, click **Choose folder…** again and cancel the picker.

**Expect:**
- Step 1 checks **Always this folder** with `<work>/site-b` (drafted), then saves it as `defaultFolder`.
- Cancelling the picker changes nothing (Apply stays greyed out).

### SET-36 · "Last used" unpins
`P2` · `config` `agent`

**Needs:** a pinned folder; `lastFolder` = `<work>/site-a`.

1. On **Folders** check **Last used**, **OK**. In the card click **New agent**.

**Expect:**
- `defaultFolder` is gone from `<data>/config.json`; the launch line shows `<work>/site-a` without a pin.
- The agent starts in `<work>/site-a`.

## Session history

### SET-38 · The project folders table
`P2` · `config`

**Needs:** finished sessions in `<work>/site-a` and `<work>/site-b`.

1. Open **Session history**. Read the table. Tick **Pinned** of `<work>/site-b`, **OK**. Open **History** in the card.

**Expect:**
- Columns **Pinned**, **Shown**, **Folder**; rows for the pinned, hidden, recent and read folders.
- The `site-b` tab comes right after **All**; `config.json` `history.pinned` holds the folder.

### SET-39 · Hiding a folder from the history
`P2` · `config`

1. Untick **Shown** of `<work>/site-a`, **OK**. Open **History**. Look at **Recent** in the card.
2. Tick **Shown** again, **OK**.

**Expect:**
- Step 1: no `site-a` tab and none of its sessions in the history; `history.hidden` holds the folder; Recent still lists them.
- Step 2: the tab and the sessions return; the folder leaves `history.hidden`.

### SET-40 · "Add folder…" offers a folder the history has not read
`P3` · `config`

1. Click **Add folder…**, pick `<work>/folder with spaces` (no sessions there). Close with **Cancel**; reopen the page.
2. Add it again, tick **Pinned**, **OK**.

**Expect:**
- The folder gets a row at once; after step 1 the row is gone (nothing was ticked, nothing saved).
- After step 2 it is in `history.pinned` and keeps its row.
