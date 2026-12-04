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
- The same view laid out twice for two layouts (one hidden) may repeat an id; the engine takes the shown one.
- Composite controls (`CardButton`, `SelectBox`, `RadioRow`) take the id on the control itself; the engine finds the
  tap inside it. Parts with no id of their own are never targets.
- Renaming an id changes the specs that use it in the same commit.
- Windows are named after their page: `card`, `history`, `settings` (`VisualTree.WindowName`).

## Ids

| Window | Id | Control |
|---|---|---|
| card | `card-new-agent` | New agent |
| card | `card-new-agent-folders` | the arrow beside it (New agent in…) |
| card | `session:<session id>` | a running session's row (`model`: `Row.Title`, `Row.Working`, `Row.PercentText`, `Row.Details`…); a Codex process without a rollout yet is `session:codex-<pid>` |
| card | `tile:<subscription id>` | a subscription's tile, icon or list row (`tile:main`, `tile:codex`, `tile:antigravity`…); a click picks its agent for New agent |
| settings | `settings-close` | close (×) in the header |
| settings | `settings-search` | search field |
| settings | `settings-nav:<SettingsPageId>` | a page in the tree (window) or tabs (card) |
| settings | `settings-language` | Language › language select |
| settings | `settings-ok`, `settings-cancel`, `settings-apply` | OK / Cancel / Apply |
| any | `select-option:<value>` | an option's row in an open select's list (`SelectOption.IdOf`) |
