# Control ids

The test engine finds controls by `AutomationId`, and the journal names them by it. Every control a test or the journal
needs carries one.

## Rules

- Named after the control's role, lowercase kebab-case, prefixed with its window or area: `settings-ok`,
  `settings-language`.
- Repeated rows: the role, `:`, and the row's domain key as the app spells it — `settings-nav:Language`,
  `select-option:Ru`, `subscription:<id>`. Never translated text, a counter, a list index or anything that changes
  while the row means the same thing.
- A control inside a row keeps a plain role id (`rename`) and is reached through the row:
  `{"path": ["subscription:work", "rename"]}`.
- A row's key may be a path (`install:C:\Users\user\.local\bin\claude.exe`); `queryAll` with an id that ends in `*`
  (`install:*`) lists every row.
- The same view laid out twice for two layouts (one hidden) may repeat an id; the engine takes the shown one.
- Composite controls (`CardButton`, `SelectBox`, `RadioRow`) take the id on the control itself; the engine finds the
  tap inside it. Parts with no id of their own are never targets.
- Renaming an id changes the specs that use it in the same commit.
- Windows are named after their page: `card`, `history`, `settings`, `add-subscription`, and remote agents'
  `add-machine`, `clean-machine`, `folder-review` (`VisualTree.WindowName`; the Windows client registers them in
  `OpenWindows`).

## Ids

| Window | Id | Control |
|---|---|---|
| card | `card-new-agent` | New agent |
| card | `card-new-agent-folders` | the arrow beside it (New agent in…) |
| card | `card-cancel-launch` | beside them while an agent is on its way: cancels its launch (Windows) |
| card | `session:<session id>` | a running session's row (`model`: `Row.Title`, `Row.Working`, `Row.PercentText`, `Row.Details`…); a Codex process without a rollout yet is `session:codex-<pid>`; its buttons `focus`, `open-folder`, `stop` show while the row is hovered (`hover`) |
| card | `card-session-count`, `card-no-sessions` | the number in the Active sessions header; "No active sessions" |
| card | `card-history`, `card-settings` | History in the Recent header; the gear in the footer |
| card | `tile:<subscription id>` | a subscription's tile, icon or list row (`tile:main`, `tile:codex`, `tile:antigravity`…; `model`: `Row.Id`, `Row.Name`, `Row.Plan`, `Row.PlanName`, `Row.IsDefault`, `Row.LaunchName`, `Row.Tooltip`, `IsSelected`, `RingsText`); a click picks its agent for New agent |
| card | `details:<subscription id>` | the selected tile's details (name, plan, configuration, the windows with their resets; `texts`) |
| card | `card-launch-name` | the launch line's name (`Claude · Main · Plan`) |
| card | `card-add-subscription`, `card-view-menu` | "+" (a menu of the three agents, each opening the Add subscription window) and the view button over the tiles |
| card, history | `recent:<session id>` | a finished session's row in Recent (card) and the session history, with its buttons `resume` (card) and `pin` (shown while hovered), and in the history `open`, the row's text, whose click resumes (`model`: `Row.Title`, `Row.IsPinned`…) |
| history | `history-search`, `history-loading`, `history-results` | the query box; "Reading sessions…"; the rows' container |
| history | `history-tab:<folder>` | a folder's tab; `history-tab:all` is All |
| card, history | `menu-item:<id>` | a row of a menu the app draws, by its entry's `MenuCommand.Id` (the "+" menu: `claude`, `codex`, `antigravity`) |
| add-subscription | `add-subscription-steps`, `add-subscription-step:<AddSubscriptionStep>` | the header and a step of the path (`Machine`, `Agent`, `Server`, `HostKey`, `Access`, `Check`, `Install`, `Subscription`; `model`: `IsCurrent`, `IsDone`) |
| add-subscription | `add-subscription-machine:<machine id>` (`local` for this computer), `add-subscription-new-server`, `add-subscription-next` | Machine: the rows (`model`: `Value`, `Text`, `Detail`, `IsChecked`, `IsEnabled`; the new server's `Value` is `+new`) and Next |
| add-subscription | `add-subscription-install-intro`, `add-subscription-method:<InstallMethod>`, `add-subscription-install-help`, `add-subscription-install` | Agent: the agent's install where it is missing |
| add-subscription | `add-subscription-folder-name`, `add-subscription-folder-warning`, `add-subscription-folder-error`, `seed:<item>` | Subscription: a Claude, Codex or Antigravity folder form |
| add-subscription | `add-subscription-memory` | Subscription, the folder form: Connect to common memory (a subscription of this computer) |
| add-subscription | `add-subscription-toolkit` | Subscription, the folder form: Connect to shared toolkit (while the toolkit is on) |
| add-subscription | `add-subscription-sign-in-intro`, `add-subscription-sign-in-name`, `add-subscription-sign-in-name-error`, `add-subscription-sign-in`, `add-subscription-signed-in` | Subscription: the main subscription's sign-in with the name it gets (and why a name was refused), and its result |
| add-subscription | `add-subscription-browser`, `add-subscription-browser-intro`, `add-subscription-browser-profile`, `add-subscription-new-browser-profile`, `add-subscription-no-browsers`, `add-subscription-browser-help` | Subscription, after one added on this computer: its browser profile (options `browser/folder`, none `""`); Done (`add-subscription-add`) saves it, Close skips it |
| add-subscription | `add-subscription-add`, `add-subscription-back`, `add-subscription-close`, `add-subscription-busy`, `add-subscription-error` | Add (or Add and sign in), Back, Cancel / Close, the wait or call on its way, the step's problem |
| add-subscription | the `add-machine-*` ids below, `add-machine-required-agent`, `add-machine-continue` | a new server's steps inside the window: Add machine's own controls, the agent ticked for good, Next after the setup |
| settings | `settings-close` | close (×) in the header |
| settings | `settings-search` | search field |
| settings | `settings-nav:<SettingsPageId>` | a page in the tree (window) or tabs (card); `model.HasMark`: the dot after its title (the shared toolkit's conflicts wait: Toolkit, and Agents while closed) |
| settings | `settings-crumb-section`, `settings-crumb-page` | the breadcrumbs: the section above the page (hidden for a top-level page), the page |
| settings | `settings-language` | Language › language select |
| settings | `tiles-view` | Tiles › how the card shows the subscriptions: select (options `auto`, by their number; `Row`, `TwoRows` for icons, `List`) |
| settings | `folders-last`, `folders-pinned`, `folders-choose` | Folders › the last used folder, Always this folder (its `detail` is the folder), Choose… |
| settings | `folders-search`, `folders-sort-folder`, `folders-sort-used`, `launch-folder:<folder>` with `shown` | Folders › the table of New agent in's folders: its search, the sorting headers, a row and its Shown cell (Windows) |
| settings | `history-folder:<folder>` | Session history › a folder's row (`model`: `Folder`, `IsPinned`, `IsShown`) with its cells `pinned` and `shown` |
| settings | `shortcut:<HotkeyAction>` | Keyboard shortcuts › an action's row (`shortcut:ToggleCard`; `model`: `Title`, `Keys`, `IsSet`, `IsRecording`); a double click records; `shortcuts-filter` filters |
| settings | `settings-ok`, `settings-cancel`, `settings-apply` | OK / Cancel / Apply |
| settings | `<name>-sheet`, `sheet-title`, `sheet-steps`, `sheet-step:<Step>`, `sheet-back`, `sheet-next`, `sheet-close`, `sheet-busy`, `sheet-resize` | a sheet over the settings window (docs/settings-sheets/PLAN.md): the card, its title, the path (`model`: `IsCurrent`, `IsDone`), Back, Next (a step's own action keeps the id of the button it replaced), Cancel / Close, the busy line, the corner grip that makes it bigger (Windows, Linux) |
| settings | `subscriptions-agent` | Subscriptions › Agent: select |
| settings | `subscriptions-add`, `subscriptions-remove`, `subscriptions-rename` | the table's "+" (the Add subscription window for the page's agent, the page's machine offered first), "−", ✎ (the selected subscription's sheet) |
| settings | `subscriptions-rows` | the table's rows; each row `subscription:<id>` (`model`: `Name`, `Plan`, `IsDefault`, `IsSelected`) with its cells `default` (the radio), `name` (a tap selects, two open its sheet), `plan` |
| settings | `subscriptions-empty`, `subscriptions-help` | "Not signed in" / nothing to show; the help under the table |
| settings | `subscriptions-memory`, `subscriptions-memory-connect`, `subscriptions-memory-help` | in the subscription's sheet (this computer's only): Connect to common memory, saved by Save, and the line under it |
| settings | `subscriptions-browser`, `subscriptions-browser-profile`, `subscriptions-open-browser`, `subscriptions-new-browser-profile`, `subscriptions-no-browsers`, `subscriptions-browser-help` | in the subscription's sheet (this computer's only): its browser profile (options `browser/folder`, none `""`; drafted, Cancel takes it back) |
| settings | `subscription-sheet`, `subscription-name`, `subscription-save`, `subscription-error` | the subscription's sheet: the name (disabled where the agent has no subscriptions of its own), Save, a refusal |
| settings | `subscriptions-make-master`, `subscriptions-take-from-master`, `subscriptions-give-to-master` | the master's buttons (Take from / Give to open the sync's sheet) |
| settings | `sync-sheet`, `sync-form`, `seed:<key>`, `sync-form-changes`, `sync-form-nothing`, `sync-form-error`, `sync-form-done`, `sync-form-apply` | the sync with the master: Choose (the items), Review (a change to a line, or nothing), Sync, Done |
| settings | `configurations-agent`, `configurations-add`, `configurations-remove`, `configurations-copy`, `configurations-edit` | Configurations › Agent: select; "+" (a new configuration's sheet), −, copy, ✎ (the selected one's sheet; a double click on a row opens it too) |
| settings | `configurations-rows` | the table's rows; each row `config:<id>` (`config:none` for No configuration; `model`: `Key`, `Name`, `Arguments`, `IsDefault`, `IsSelected`) with its cells `default`, `name`, `arguments` |
| settings | `configurations-scope`, `configurations-help` | the subscription select (options `` for all of them, else the subscription's id; with one picked the table starts with `config:inherit`); the help |
| settings | `telemetry-agent`, `telemetry-switches`, `telemetry-help`, `telemetry-note` | Telemetry › Agent: select; the agent's telemetry switches, rows `telemetry:<id>` (`claude-telemetry`, `claude-error-reports`, `codex-analytics`) with the check `off`; their help; the note shown instead for the Antigravity CLI |
| settings | `config-sheet`, `config-start:<empty, preset id>`, `config-name`, `config-add-flag`, `config-add-variable`, `config-remove-variable`, `config-preview`, `config-problems`, `configurations-tray-variables`, `config-done` | a configuration's sheet: Start (a new one's starts, the name), Flags, Variables, Check (the command line, the problems, what the tray sets itself), Add / Done |
| settings | `env:<name>` | a variable's row on the sheet's Variables step, with its `value` box (a typed name's row follows the name) |
| settings | `versions-agent` | Installations › Agent: select (options `Claude`, `Codex`, `Antigravity`) |
| settings | `versions-rescan` | ↻ scan again and reload the versions |
| settings | `versions-installs` | the table's rows; each row `install:<executable>` (`model`: `Executable`, `Method`, `Version`, `IsTray`, `IsOnPath`, `IsSelected`) with its cells `tray` (the radio: drafts the tray's install), `method`, `version`, `path` (a tap selects the row) |
| settings | `versions-not-installed` | **Not installed** in the table |
| settings | `versions-installs-help` | the help under the table |
| settings | `versions-install`, `versions-switch`, `versions-uninstall` | over the table: **Install…** (while the agent has no install), **Switch version…** and **Uninstall…** (the selected install), each opening its sheet |
| settings | `install-sheet`, `versions-install-method`, `versions-install-help`, `versions-install-run` | Install: **Install with:** select (options `Native`, `Standalone`, `Script`, `Npm`, `WinGet`, `Homebrew`), the command line, **Install** |
| settings | `switch-sheet`, `versions-target`, `versions-switch-run` | Switch version: **Switch the selected install to:** select (options are versions), **Switch** |
| settings | `versions-feed-status`, `versions-switch-help`, `versions-still-updating` | in the Switch version sheet: the feed's line (`latest X · checked HH:MM`), what a switch runs, the updates-still-on note |
| settings | `uninstall-sheet`, `versions-sheet-subject`, `versions-uninstall-help`, `versions-uninstall-run`, `versions-sheet-done` | Uninstall: what removing the install does and the command, **Uninstall**; in any of the three, the result once the scan shows it |
| settings | `versions-updates-title`, `versions-freeze`, `versions-freeze-help`, `versions-updates-note` | the **Updates** title (`isMatch` when a search hits it), **Freeze updates**, what it writes, who updates the install |
| settings | `versions-drift`, `versions-drift-text`, `versions-switch-back`, `versions-keep` | a frozen agent that moved on: the warning, **Switch back to …**, **Keep …** |
| card | `tile:<machine>/<id>` | a server's subscription's tile (its key); its mark `tile-machine`, a launch's first-copy bar `tile-progress`; the details' `details-unavailable` (why its machine cannot be reached) |
| card | `card-launch-note` | under the launch line: a first copy's progress, or why the selected server cannot be reached |
| card | `card-launch-progress` | under the note: the first copy's bar, without a value until a total is known (Windows) |
| card | `session:<id>` of a server | also `session-machine` (the server mark), `session-detached`, `session-attaching` (the ring), and the hover buttons `attach` (detached) and `resolve` (conflicts or a diverged branch) |
| settings | `mcp-help`, `tokens-help` | Agents › MCP server: what the server and its tokens are |
| settings | `tokens-add`, `tokens-remove`, `tokens-edit`, `tokens-copy`, `tokens-copy-entry`, `tokens-note` | the tokens table's "+ − ✎", **Copy the token**, **Copy JSON**, and what became of the last copy |
| settings | `tokens-rows`, `tokens-empty` | the rows; each `token:<name>` (`model`: `Name`, `Rights`, `Subscriptions`, `IsSelected`) with its cells `name`, `rights`, `subscriptions`; the text of an empty table |
| settings | `token-sheet`: `token-name`, `token-problem`, `token-open`, `token-send`, `token-headless`, `token-skill`, `token-subscriptions`, `token-done` | a token's sheet: its name, why it cannot be kept, what an agent with it may do, the skill about the server, the subscriptions (each `token-subscription:<id>`, its other token as `detail`), **Add** / **Done** |
| settings | `stop-action` | Launch › Method: what Stop closes (options `CloseTab`, `CloseWindow`) |
| settings | `settings-nav:Machines`, `settings-nav:FolderSync`, `settings-nav:Mutagen` | Settings › Machines and the pages under it (Folder sync and Mutagen: Windows and macOS) |
| settings | `machines-add`, `machines-remove`, `machines-rename` | the machines table's "+ − ✎" |
| settings | `machines-rows` | the rows; each `machine:<id>` (`machine:local` first; `model`: `Name`, `Address`, `State`, `IsSelected`, `IsEditing`) with its cells `name`, `address`, `state`; while renamed `machine-name`, `machine-name-save` |
| settings | `machine-details`, `machine-connection`, `machine-problem`, `machine-address`, `machine-key`, `machine-build`, `machine-memory` | the selected server's details; `machine-memory` is its part of the shared memory in a line |
| settings | `machine-update`, `machine-update-help`, `machine-clean`, `machine-subscriptions`, `machine-installs`, `machine-folders` | Update… (its sheet), why it is needed, Clean…, the links to its pages (`machine-folders`: to its folders on Folder sync, Windows and macOS) |
| settings | `update-sheet`, `update-sheet-reason`, `machine-update-run`, `machine-update-done` | a server's update sheet: why, **Update**, the run's steps `run-step:*`, what it did |
| settings | `folder-sync-machine`, `folder-sync-machine-note`, `folder-sync-no-servers`, `folder-sync-machines` | Folder sync (Windows and macOS): the server select (options: the servers' ids) and its not-connected note; without a server, the text and the link to Machines |
| settings | `folders-add`, `folders-unmap`, `folders-rows`, `folders-empty` | the server's folders table (on Folder sync where the client has the page, else under the server's details on Machines); rows `folder:<local folder>` (`model`: `LocalFolder`, `ServerFolder`, `State`, `Level`, `IsSelected`, on Windows and macOS `Synced`; Windows has its cell `synced`) |
| settings | `folder-details`, `folder-state`, `folder-facts`, `folder-exchange`, `folder-open` | the selected mapping; on Windows and macOS `folder-facts` holds `folder-copy`, `folder-files`, `folder-history`, `folder-line-endings` |
| settings | `mutagen-facts`, `mutagen-version`, `mutagen-daemon`, `mutagen-program`, `mutagen-data`, `mutagen-error` | Mutagen (Windows and macOS): the tool's facts and why they could not be read |
| settings | `memory-enable`, `memory-error`, `memory-retry`, `memory-facts`, `memory-state`, `memory-progress`, `memory-version`, `memory-program`, `memory-data`, `memory-size`, `memory-address` | Memory: the shared memory's switch, what keeps its store from running with Try again, and the store's facts |
| settings | `memory-clean`, `memory-cleaned`, `memory-import-find` | Memory: Clean all and its line; while the store runs, "Scan for built-in memories…", which opens the import's sheet |
| settings | `memory-browse` | Memory, while the store runs: "Browse the memory…", which opens the browser's window |
| memory-browser | `memory-browser-search`, `memory-browser-refresh`, `memory-browser-project`, `memory-browser-kind`, `memory-browser-writer`, `memory-browser-sort`, `memory-browser-direction`, `memory-browser-upkeep` | the search, Refresh, the three filters, the order and its direction, the box that lists the store's own reports (`isChecked`) |
| memory-browser | `memory-browser-pages`, `memory-page:<project>/<path>`, `memory-browser-count`, `memory-browser-empty`, `memory-browser-error` | the list (only the rows in sight exist), a page's row, "12 of 412 pages", the line of an empty list, a refusal |
| memory-browser | `memory-page-title`, `memory-page-added`, `memory-page-changed`, `memory-page-project`, `memory-page-kind`, `memory-page-path`, `memory-page-session`, `memory-page-error` | the open page's facts |
| memory-browser | `memory-page-edit`, `memory-page-mode`, `memory-page-read-only`, `memory-page-session-note`, `memory-page-editor`, `memory-page-save`, `memory-page-save-over`, `memory-page-cancel`, `memory-page-markdown` | Edit, Markdown or source, why there is no Edit, what becomes of a session summary's edit, the edited text with its buttons (Save over it: after a conflict), the text as Markdown |
| memory-browser | `memory-page-versions`, `memory-version:now`, `memory-version:<id>`, `memory-page-body`, `memory-page-diff`, `memory-page-same` | its versions (more than one), its text, what the chosen version changed, the line when that is nothing |
| settings | `memory-import-sheet`, `memory-import-filter`, `memory-import-select-all`, `memory-import-rows`, `memory-import-no-match`, `memory-import-ticked`, `memory-import-working`, `memory-import:<agent>:<project>:<type>`, `memory-import-none`, `memory-import-error`, `memory-import-done`, `memory-import-run` | the import's sheet: Find (the folders read as it opens; nothing found ends here), Choose (a check box per agent, project and type), Import and what it did |
| settings | `toolkit-enable`, `toolkit-error`, `toolkit-counts`, `toolkit-last-pass` | Toolkit: the shared toolkit's switch (ticking it opens the first merge's sheet; unticking saves at once), a refusal, what the toolkit holds and when it last checked (shown while it is on) |
| settings | `toolkit-subscriptions`, `toolkit-subscription:<machine>/<subscription>` | Toolkit: every subscription's box (`local` for this computer; `isChecked`; a tick while the toolkit is on opens that subscription's merge) |
| settings | `toolkit-conflicts`, `toolkit-conflicts-list`, `toolkit-resolve` | Toolkit: the conflicts that wait (a line each) and Resolve…, which opens them in the sheet |
| settings | `toolkit-merge-sheet`, `toolkit-conflict:<id>`, `toolkit-variant:<conflict>:<variant>`, `toolkit-merge-no-conflicts`, `toolkit-merge-changes`, `toolkit-merge-no-changes`, `toolkit-merge-error` | the merge's sheet: Conflicts (a radio button per variant, `text` its label), Changes (a folder's name, then a line per entry), the action under `sheet-next` (Turn on, Connect, Apply); resolving has no steps |
| settings | `toolkit-history`, `toolkit-history-empty`, `toolkit-history-list`, `toolkit-history-row:<record>`, `toolkit-history-all`, `toolkit-history-clear` | Toolkit: the History part (also while the toolkit is off): the newest five changes (`text` the change's cause and origin; a row opens it in the sheet), All changes…, Clear history… |
| settings | `toolkit-history-sheet`, `toolkit-history-records`, `toolkit-change:<record>`, `toolkit-history-more`, `toolkit-history-none`, `toolkit-history-filter`, `toolkit-history-widen`, `toolkit-change-entries`, `toolkit-change-entry:<kind>/<name>`, `toolkit-restore`, `toolkit-history-narrow`, `toolkit-diff`, `toolkit-diff-line:<n>`, `toolkit-undo-text`, `toolkit-history-note`, `toolkit-history-error` | the history's sheet: the changes (`<record>` is the record's id), Older changes, the narrowed list's heading and All entries, the open change's entries, Restore this version, Only this entry, the chosen entry's diff a line each from 0 (headings, `+ ` and `− ` lines), what an undo puts back and leaves, what the last action did; the action Undo this change is `toolkit-undo` |
| settings | `toolkit-clear-sheet`, `toolkit-clear-help`, `toolkit-clear-error`, `toolkit-clear-history` | Clear history…: what it forgets, a refusal, the action |
| settings | `mutagen-refresh`, `mutagen-sessions`, `mutagen-session:<name>` with `detail`, `mutagen-empty` | its sessions table (`model`: `Folder`, `Server`, `Status`, `Level`, `Cycles`, `Detail`) |
| settings | `folder-conflicts`, `conflict:<path>`, `diverged:<ref>` with `keep-local`, `keep-server` | its conflicts and diverged refs |
| settings | `folder-problems`, `folder-problem:<FolderProblemKind>` | its problems |
| settings | `folder-patterns-summary`, `folder-patterns-open` | how many own patterns the folder has, and Own patterns… |
| settings | `patterns-sheet`, `folder-patterns`, `folder-save-patterns`, `folder-patterns-error`, `folder-git-rules` | the patterns' sheet: the patterns one a line, Save patterns, a refusal, git's rules |
| settings | `subscriptions-machine`, `subscriptions-machine-note`, `versions-machine`, `versions-machine-note` | the machine select on Subscriptions and Installations (options: machine ids, `local` first) and a server's not-connected note |
| add-machine | `add-machine-steps`, `add-machine-back`, `add-machine-busy`, `add-machine-error` | the step header, Back, a call on its way, the step's problem |
| add-machine | `add-machine-step:<AddMachineStep>` | a step of the header (`Server`, `HostKey`, `Access`, `Check`, `Install`; `model`: `IsCurrent`, `IsDone`) |
| add-machine | `add-machine-password-label` | the password box's label ("Password:", a key login's "sudo password…") |
| settings | `machine-name-error` | the rename editor's refusal |
| settings | `versions-installs-field` | Installations › the installs table's label ("Found on build box:") |
| card | `menu-item:choose-folder` | "Choose folder…" in the folders menu (the arrow beside New agent) |
| card | `folder-search`, `folder:<n>`, `folder-hide:<n>` | the folders menu's search, a folder's row and its hide button, by its place in the whole list (Windows) |
| add-machine | `add-machine-address`, `add-machine-port`, `add-machine-login`, `add-machine-auth:<SetupAuth>`, `add-machine-key-file`, `add-machine-browse`, `add-machine-password`, `add-machine-password-again`, `add-machine-next` | Server |
| add-machine | `add-machine-key-type`, `add-machine-fingerprint`, `add-machine-key-trusted`, `add-machine-key-moved`, `add-machine-trust` | Host key |
| add-machine | `add-machine-name`, `add-machine-key`, `add-machine-new-key`, `add-machine-no-keys`, `add-machine-agent:<AgentKind>`, `add-machine-note`, `add-machine-agents-sudo` (Windows), `add-machine-check` | Access |
| add-machine | `add-machine-findings`, `add-machine-refusal`, `add-machine-existing`, `add-machine-setup`, `add-machine-clean-first` | Check |
| add-machine | `add-machine-cancel-run`, `add-machine-retry`, `add-machine-done`, `add-machine-close` | Install |
| add-machine, clean-machine, settings | `run-steps`, `run-step:<step>[:<agent>]` (`model`: `Name`, `State`, `IsCurrent`), `run-output`, `run-output-toggle`, `run-failure`, `run-output-copy`, `run-failure-copy` | a run's steps (`run-step:agent:Codex`), its output and its failure, the copy buttons of the output and of the failure's detail (Windows) |
| clean-machine, add-machine | `clean-intro`, `clean-sign-ins`, `clean-transcripts`, `clean-projects`, `clean-all-note`, `clean-keep-note`, `clean-confirm`, `clean-cancel-run`, `clean-result`, `clean-kept`, `clean-close` | the clean's choices, run and result |
| folder-review | `review-intro`, `review-git-rules`, `review-ignored-now`, `review-patterns`, `review-crlf`, `review-crlf:Lf`, `review-crlf:Crlf`, `review-crlf-uncommitted`, `review-error`, `review-confirm`, `review-cancel` | a folder's review before its first copy |
| any | `select-option:<value>` | an option's row in an open select's list (`SelectOption.IdOf`) |
