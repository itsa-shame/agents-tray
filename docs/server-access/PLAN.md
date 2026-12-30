# What a server gets of this computer's

Until 0.13.0 a connected server got this computer's data by itself. The shared toolkit wrote every MCP server into the
folders of the server's subscriptions with its variables and headers, the keys of other tools among them; the shared
memory gave the server a key and a port to the store. It went the other way too: an MCP server or a skill changed on the
server came into the folders here, and an agent here would run it. From now on a server gets nothing the user has not
let it have.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | Nothing goes to a server by itself, whatever this computer's settings say. The backend holds it back (`ServerAccess`), not a client. | A key that left cannot be taken back, and every way to launch must meet the same rule. |
| 2 | The user is asked at every launch of an agent on a server, with the last answer ticked; at first nothing is. | The choice was made on 2026-12-30: one key too many is worse than one question more. |
| 3 | A session another agent opens is not asked about and brings nothing new to the server. | Nobody may be there to answer. |
| 4 | Each MCP server is offered on its own and says whether it carries variables or headers, or an argument or address that looks like a key; never their values. | One key too many is what this is about. |
| 5 | A server only receives. What is changed, added or removed there never comes here, also for an entry it was given; the next pass writes the toolkit's value again. | A server that was broken into must not put a program into the agents here. |
| 6 | What was given is held by the launch it was given for and taken back when that launch's session has ended; a server has what all its running launches were given together. A launch whose session does not show up in ten minutes loses it. | It should not lie there longer than it is used. |
| 7 | An entry the toolkit wrote there is replaced and removed without a backup, except a text (a skill, a rule, a subagent) someone changed there. | A backup would keep the key on the server. |
| 8 | An entry of the server's own stays, also under a name the toolkit has. | It is not ours to remove. |

All agents on a server run as one user: what one was given, the others can read while it lies there. The window says so.

## How it works

- `launch.launch` on a server without `access` is answered `accessNotGiven` with a `ServerAccessOffer`; the client shows
  its window (`server-access`) and launches again with the `ServerAccessAnswer`. It comes after the folder's review. With
  the shared toolkit, the shared memory and the agents' sessions all off there is nothing to offer and nobody is asked.
- `ServerAccessDesk` makes the offer and puts the answer into effect: the toolkit's pass is waited for, so the entries are
  there when the agent reads its settings.
- `ServerAccess` keeps the last answers and the running launches' in `<data>/server-access.json`: names, no keys. Every
  answer of a connected server goes through `Observe`, which takes back what ended ten seconds ago or more. A server that
  is not connected loses nothing until it answers. The merged scan cannot be used for it: a server answers later than
  this computer, so its part there is nearly always an old one (`Stale`).
- In the toolkit a server's folder is a `FolderSnapshot` with `ReceivesOnly` and `Allowed`. The planner takes no edits
  from it, writes what is allowed and removes the toolkit's own entries that are not. The ledger's marks tell which those
  are, so what an older version wrote there goes at the first pass after the update.
- A server that may have nothing still takes part in the passes while it follows this computer's toolkit: only so can
  the entries be taken back.
- The memory's forward and the server's key, and what agents there may do with others, follow the same grants
  (`MemoryForwards`, `MemoryServers`, `ServerAgentSessions`).

## Steps

1. **Nothing by itself.** Done 2026-12-30.
2. **The question** in the three clients, the entries by name, taking back. Done 2026-12-30: unit tests; `RemoteToolkitTests`
   against a Docker server (the key is in no file of the service user after it was taken back, also when the link was
   down meanwhile); `e2e/specs/12-remote-agents/access.spec.ts` (REM-32).
3. **Tokens for the tray's own MCP server**, made by the user, each with a name and the modes it allows (type and wait,
   type and send in a visible terminal, run without a terminal), in place of the two boxes. The token goes into the
   entry's variables, never onto a command line. A deleted token is refused at once. They are on Settings › Agents › MCP
   server, where the two boxes moved from Launch › Method on 2026-12-30.
4. **Type and send**: `open_session` with `send`. Enter is pressed only once the prompt has stayed on the screen.

## Known limits

- An agent that read a key while it was there may have kept it. Taking back removes the tray's files, not what an agent
  or another program on the server copied.
- Backups that 0.12.0 and 0.13.0 made on servers may hold keys; the tray does not touch them.
