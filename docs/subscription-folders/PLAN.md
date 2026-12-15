# Claude subscriptions in folders, master subscriptions and their sync

A Claude subscription besides the main one is a long-lived token from `claude setup-token` today. Such a token is
limited to inference: Remote Control, Claude in Chrome and cloud sessions refuse it. This plan adds a third kind of
Claude subscription, a configuration folder of its own (`CLAUDE_CONFIG_DIR`) with a full sign-in, as Codex and
Antigravity have; a master subscription per agent; and sync of a subscription's skills, rules and settings with its
master on demand. Nothing is synced continuously.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | A Claude subscription can be a folder `<data>/claude/<id>`, given to Claude Code as `CLAUDE_CONFIG_DIR`; it signs in with `claude auth login` in a terminal the tray opens. Token subscriptions stay (the Add subscription window offers them as the second way). | Claude Code keeps a login per configuration folder, on macOS in a Keychain entry keyed to the folder (code.claude.com/docs/en/authentication: "a session with a different CLAUDE_CONFIG_DIR reads a different entry"); `claude auth status` in an empty folder answers `loggedIn: false` (checked on Windows, 2.1.347). |
| 2 | A Claude subscription is a folder when it is not the main one and has no token. | No new column: every stored Claude subscription so far has a token. |
| 3 | Signed in and plan of a Claude folder: `oauthAccount` in `<folder>/.claude.json` (`planDisplayName`); the file is read, no process is started. | `.claude.json` sits in the folder on every OS, also where the credentials are in the Keychain. |
| 4 | A session belongs to the subscription whose folder holds its session file and transcript (a launch marker or the status line's account still wins); Recent, History and Resume read every Claude folder and resume in the session's own folder. | Claude Code marks a transcript with the account that owns it and asks or refuses when another account continues it. Sessions are never copied between folders. |
| 5 | Every agent has one master subscription per machine, the main one at first. A Claude token subscription cannot be master (it has no folder). Stored in a table of its own (schema 8). | The reference the Add subscription window copies from and the sync buttons compare with. |
| 6 | The Add subscription window copies the chosen items from the master into the new folder; skills and rules are ticked. | User's choice (2026-12-15): from the master, not from the default subscription. |
| 7 | Settings › Subscriptions: a master mark; **Make master**; **Take from master** (master → selected) and **Give to master** (selected → master). | User's choice: both directions, by hand. |
| 8 | Sync mirrors the chosen items: what the source lacks is removed from the target, what differs is replaced. A preview lists every added, replaced and removed file first; what is replaced or removed is copied to `<data>/sync-backups/<time>-<agent>-<id>/` before. | User's choice: mirror with a preview. The backup makes a wrong direction recoverable. |
| 9 | Items (the window's copy list and the sync list): Claude: `settings.json`, `CLAUDE.md`, `rules/`, `skills/`, `agents/`, `commands/`, `output-styles/`, MCP servers (`mcpServers` of `.claude.json`); Codex: `config.toml`, `AGENTS.md`, `skills/`, `prompts/`, `rules/`; Antigravity: `settings.json`, `mcp_config.json`. | User's choice: skills and rules, instructions, agents/commands/prompts, settings and MCP. |
| 10 | Never copied or removed: Claude's `skills/.trash` and skills synced from claude.ai (a `.bucket-*` marker inside), Codex's `skills/.system`; credentials, `.claude.json` beyond `mcpServers`, sessions, memory, caches of the organization. | Synced skills belong to the account's claude.ai sync; the rest is the account's own. |
| 11 | After a copy or a sync of a settings file the tray's own entries are put back: the status line (Claude, Antigravity) and the update freeze (Claude `env.DISABLE_AUTOUPDATER`, Codex `config.toml`). | The card's limits come from the status line; a freeze holds for every folder. |
| 12 | Order: backend and the Windows client first, then the macOS and Linux ports; e2e on the host, the Mac and the App Sandbox Ubuntu VM. | As in earlier features. |

## Steps

1. **Domain and storage.** `Account.HasFolder`; Claude folder subscriptions read back (`AccountsMapper.Belongs`);
   `AccountsState.AddWithFolder(Claude)`; master per agent (`MasterOf`, `MasterOn`, `SetMaster`, removal falls back to
   the main one, a token cannot be master); column `accounts.is_master`, migration, schema 8.
2. **Core.** `AppPaths` `claude/`; `ClaudePaths.GlobalConfigFile` (`~/.claude.json`, or `.claude.json` in a set
   folder); `ClaudeSubscriptions` items, seed with the status line and MCP servers; the seed's source is the master's
   folder; `RunPlanner` and `ClaudeCommand`: `CLAUDE_CONFIG_DIR`, sign-in `claude auth login`; sessions, Recent,
   History and recent folders over every Claude folder; plans and sign-in per folder; the freeze in every Claude
   folder; a server's agent notes in the folder.
3. **Sync.** `SubscriptionSync`: preview (changes per item) and apply (backup, mirror, the tray's entries put back);
   API `subscriptions.setMaster`, `subscriptions.syncPreview`, `subscriptions.sync`; the machine contract and the relay
   for servers; the snapshot's per-subscription plans; `docs/protocol`.
4. **Sandbox.** The Claude stand-in honours `CLAUDE_CONFIG_DIR` and answers `auth login` / `auth status`.
5. **Windows client.** The Add subscription window's Claude step (folder form with the copy list, "Use a setup token
   instead"); Settings › Subscriptions master mark, buttons and the preview dialog; removal keeps or deletes a Claude
   folder; texts EN/RU; unit tests; e2e specs and test plans.
6. **macOS client**, built and tested on the Mac; one real sign-in into a test folder there (Keychain per folder).
7. **Linux client**, tested on the App Sandbox Ubuntu VM.
8. **Docs.** README, AGENTS.md (decision "one shared ~/.claude" replaced), test plans of the three OSes, CHANGELOG.
