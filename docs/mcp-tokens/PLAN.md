# Tokens for the tray's MCP server

Through the tray's own MCP server one agent opens sessions of others and runs them without a terminal
([docs/open-session](../open-session/PLAN.md)). Two boxes allowed that for every subscription of the computer at once. Now
the user makes tokens: a name, what an agent with it may do, and the subscriptions that have it. They are on Settings ›
Agents › MCP server.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | The user ticks subscriptions in a token, and the tray writes it into their settings itself. A token can also be copied for another program. | Different subscriptions can have different rights without anyone editing a settings file. |
| 2 | A subscription has one token or none; ticked in another token it moves there. | Its settings hold one entry named `agents-toolkit`. |
| 3 | A token allows up to three things: open a session whose prompt the user sends; also send that prompt, in the open terminal; run an agent without a terminal. Sending needs opening. | The three differ in what starts without the user and in what the user sees. |
| 4 | The backend checks the token at every call. The entry's flags only choose the tools an agent is shown. | A deleted token stops working at once, in sessions that run too; an old entry gives no right. |
| 5 | The token stands in the entry's variables (`AGENTS_TOOLKIT_TOKEN`), never on a command line. | Every program of the machine can read a command line. |
| 6 | The token's text stays in the backend and its encrypted database. The published settings carry the tokens without it; `settings.agentToken` gives it for a copy, the logs never do. | Every client and every state change would carry it otherwise. |
| 7 | A copy between subscriptions (a new one, a sync with the master) leaves the tray's own entry out; the shared toolkit already did. | It would give one subscription the token of another. |
| 8 | A removed subscription leaves its token. | A new one may get the same id. |
| 9 | No token goes to a server. A server the user allows it to gets the rights of all tokens together, as before. | The agents there run as one user, so any of them could use a token that lies there. |
| 10 | Nothing is taken over from the two boxes. | They were in no release. |

## Sending a prompt

`open_session` has `send` when the token allows it. The runner pastes the prompt as always and then looks at the screen:
Enter is pressed only once the prompt has stayed there for 3 s (1.5 s are enough for one the user sends). A question that
covers the prompt takes no Enter; when it is answered, the runner sees the prompt again, does not paste it twice, and
sends it. Not sent within 10 minutes, it is offered to copy like any other.

Checked on Windows on 2026-12-30 with the runner's own code and the real agents, each with a prompt of two lines:

| Agent | What happened |
|---|---|
| Claude Code 2.1.358 | sent at the first attempt, the answer came |
| Codex 0.178.0 | its hooks' review covered the prompt 0.4 s after it showed; no Enter was pressed; after the review the same prompt was sent once and answered |
| Antigravity CLI 1.6.5 | in a folder it does not trust yet, its question got neither the prompt nor Enter; in a trusted one sent at the first attempt |

## How it works

- `AgentTokens` (published, drafted by the settings window) and `AgentTokenSecrets` (the texts, by token id) in
  `AppConfig`; tables `agent_tokens` and `agent_token_subscriptions` (schema 14). A text is made when the draft is saved:
  `atk_` and 256 random bits.
- `ToolsConnections` writes each subscription's entry with its token, or removes it, when the tokens or the
  subscriptions change. `ToolsEntryJsonParts` and `ToolsEntryCodexParts` keep the entry out of copies.
- `agents-toolkit-cli mcp` reads the variable and sends the token with `launch.openSession` and `launch.runHeadless`.
  `AgentPermissions` finds the token by its text (every one is compared, in constant time) and checks its rights.
- On a server `AppConfig.AgentSessions` holds what the computer that links it allowed; its entry has no token
  (`mcp --server`).
- The clients: a table ("+ − ✎", **Copy the token**, **Copy JSON**) and a sheet. The copy is marked as a secret, so the
  clipboard's history leaves it out (Windows; macOS and Linux where the clipboard manager follows the mark).

## Known limits

- A token tells the backend which agent asks. It is no wall between agents that run as the same user: one that may read
  files can read another subscription's settings. It opens nothing from outside, since the backend's channel answers
  programs of the same user only.
- An agent sees a new token, or new rights, in its next session.
- Sending was not checked with real agents on macOS and Linux; there Enter goes through the runner's pseudo terminal
  (`PtySessionTests`).
