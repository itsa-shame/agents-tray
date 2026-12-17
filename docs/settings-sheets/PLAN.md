# Settings: forms in sheets with steps

Several settings pages carry a form under their table: the import of the agents' own memories, the selected launch
configuration's editor, the sync with the master, the copy to another agent, a new subscription's folder, the
selected subscription's browser profile and shared memory, an agent's install, version switch and removal, a
server's update and a folder's own patterns. Each one needs scrolling to reach and to use, and the page around it
loses its shape. This plan moves them into sheets with steps over the settings window; a page keeps its tables, its
help and the settings that are a single choice.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | A sheet opens over the settings window: the window dims, a card in its middle holds the title, the path of steps ("1 Choose  2 Review  3 Done"), the step's page and the buttons (Back on the left; the step's action and Cancel / Close on the right). Esc closes it as Cancel does. One sheet at a time. | The form stays in the settings it belongs to and cannot fall behind another window. Windows: an overlay in the settings view; macOS: a sheet of the settings window; Linux: an `Adw.Dialog` over it. |
| 2 | A sheet drives what the page drove: the same editors, the same backend calls, the same draft. A sheet that edits drafted settings (a configuration, a browser profile) writes into the draft; OK / Apply still save it. Cancel takes back what the sheet drafted. | No new logic per form; the page's OK / Apply keep their meaning. |
| 3 | The controls inside a sheet keep their AutomationIds where they do the same thing (`memory-import-run`, `sync-form-apply`, `config-name`, `env:<name>` …). The frame's own parts are `sheet-title`, `sheet-steps` (`sheet-step:<Step>`), `sheet-back`, `sheet-next`, `sheet-close`, `sheet-error`, `sheet-busy`; the card is `<sheet>-sheet`. A step's action button carries the id of the button it replaces. | Specs and the journal change only where a click opens the sheet. |
| 4 | The Subscriptions page's "+" opens the Add subscription window the card's "+" opens, for the page's agent; the page's own new-folder form is removed. | One way to add a subscription. |
| 5 | Telemetry stays on the Configurations page; the variables the tray sets move into the configuration sheet's last step. The freeze and the drift warning stay on the Installations page. | A single choice stays where it is read; what the tray adds to a launch is read when the launch is checked. |

## Sheets

| Sheet (card id) | Opened by | Steps | Action |
|---|---|---|---|
| Import memories (`memory-import-sheet`) | Memory: `memory-import-find` "Import built-in memories…", while the store runs | Find (the scan runs at once; none found ends here) → Choose (filter, Select all, the list filling the card, "Ticked: n of m") → Import (the spinner, then what was written) | `memory-import-run` on Choose; Back from Import goes to Choose with the new counts |
| Configuration (`config-sheet`) | Configurations: "+" `configurations-add` (new), ✎ `configurations-edit` and a double click on a row (edit) | Start (new: empty or a preset `config-start:<id>`, the name; edit: the name) → Flags → Variables → Check (the command line, the problems, what the tray sets) | Next; `config-done` on Check ("Add" / "Done"); an edited one's steps can be clicked |
| Sync with the master (`sync-sheet`) | Subscriptions: `subscriptions-take-from-master`, `subscriptions-give-to-master` | Choose (the items `seed:<key>`) → Review (`sync-form-changes` or `sync-form-nothing`) → Done (`sync-form-done` or the error) | `sync-form-apply` on Review |
| Copy to another agent (`transfer-sheet`) | Subscriptions: `subscriptions-transfer` | Target (`transfer-form-target`, the help) → Choose (`transfer-kind:<kind>`) → Review (`transfer-form-changes` or `transfer-form-nothing`) → Done | `transfer-form-apply` on Review |
| Subscription (`subscription-sheet`) | Subscriptions: ✎ `subscriptions-rename` and a double click on a row | one page: the name `subscription-name`; for this computer's subscription the browser profile (`subscriptions-browser-profile`, Open browser, New profile) and Connect to common memory (`subscriptions-memory-connect`) | `subscription-save`: the name and the memory switch saved at once, the profile drafted |
| Install (`install-sheet`) | Installations toolbar: `versions-install`, while the agent has no install | Method (`versions-install-method`, the command `versions-install-help`) → Install (a terminal runs it; the sheet waits for the scan to find the agent) | `versions-install-run` on Method |
| Switch version (`switch-sheet`) | Installations toolbar: `versions-switch`, for the selected install | Version (`versions-target`, the feed's state, the command `versions-switch-help`) → Switch (a terminal; the sheet waits for the scan to show the version) | `versions-switch-run` on Version |
| Uninstall (`uninstall-sheet`) | Installations toolbar: `versions-uninstall`, for the selected install | Check (what it runs or removes `versions-uninstall-help`) → Uninstall (a terminal; the sheet waits for the install to go) | `versions-uninstall-run` on Check; the sheet is the question the page asked |
| Update server (`update-sheet`) | Machines: `machine-update` | one page: why (`machine-update-help`), then the run's steps and `machine-update-done` | `machine-update-run`; closing it leaves the update running, opening it again shows the run |
| Own patterns (`patterns-sheet`) | Folder sync: `folder-patterns-open` under the selected folder's facts | one page: the patterns `folder-patterns`, the help, the error, git's rules `folder-git-rules` | `folder-save-patterns`; Cancel drops what was typed |

A step waiting for a terminal (install, switch, uninstall) says that the terminal does the work and the table updates
by itself; it ends when the scan shows the result, and Close is offered all the time.

## Pages after the change

| Page | Keeps |
|---|---|
| Memory | the help, the switch, Try again, the store's facts, "Import built-in memories…", "Clean all…" |
| Configurations | the agent, the table (+ − ⧉ ✎), its help, the subscriptions' own configurations, telemetry |
| Subscriptions | the machine, the agent, the table (+ − ✎, Make master, Take from / Give to master, Copy to…), its help |
| Installations | the machine, the agent, the table with Install… / Switch version… / Uninstall… and Scan again, its help, Updates (freeze, drift) |
| Machines | the table and the selected server's facts, Update…, Clean…, the links |
| Folder sync | the table and the selected folder's state, facts, conflicts, problems, "Own patterns…" |

## Stages

| Stage | What | Checked by |
|---|---|---|
| W | The Windows client: the frame, the ten sheets, the pages; texts EN/RU; unit tests of the sheets' view models; e2e page objects and specs; ui-ids, test plans, CHANGELOG | WinUI tests; e2e of the touched specs on the win11 VM |
| M | The macOS client, the same sheets | Swift tests and the touched e2e specs on the Mac |
| L | The Linux client, the same sheets | pytest, pyright, ruff and the touched e2e specs on the ubuntu VM |

One local commit per stage on `feature/shared-memory`.
