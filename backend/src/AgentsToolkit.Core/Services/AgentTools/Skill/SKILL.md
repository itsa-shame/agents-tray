---
name: agents-toolkit
description: "Hand work to another coding agent (Claude Code, Codex, Antigravity) or get its answer through the agents-toolkit MCP server: open_session, run_headless, headless_result, stop_headless, list_targets. Use it whenever the user wants another agent, another model or another of their subscriptions involved, also when they name no tool: hand this over to Codex, open a separate session for it and start it, ask Codex for a second opinion or a review, let two agents solve it and compare, run it on my other account or on the server. Read it before the first call of one of these tools, and when such a call was refused or its prompt did not arrive. Not for your own subagents, and not for a question you can answer yourself."
metadata:
  # Agents Toolkit writes this file and keeps it up to date. Remove the next line to make the file yours.
  managed-by: agents-toolkit
---

# Working with other agents

The MCP server `agents-toolkit` belongs to the Agents Toolkit app on the user's computer. It opens sessions of other coding
agents, each in a terminal of its own, and runs them without a terminal when you need the answer yourself.

What you may do is the user's choice, made in the app. A tool or a parameter you do not see was not given to you. Say so when
it matters, and do not reach the same end through the shell (`codex exec`, `claude -p`): that would take the choice away from
the user, and the app could neither show nor stop such a run.

## Choose the way

| The user wants | Do |
|---|---|
| a separate session that they lead: they read the prompt first and start it | `open_session` |
| a separate session that starts working at once, while they watch or do something else | `open_session` with `send: true` |
| an answer back in this conversation: a second opinion, a review, another solution to compare | `run_headless` |
| your own task split up and done faster | your own subagents, if you have them |

- An opened session tells you nothing afterwards. If you need the result, use `run_headless`.
- `send: true` starts work nobody has read. Use it when the user's words ask for the start ("start it", "let it run", "do it
  in Codex now"). After "open" or "prepare" leave it out: the prompt then waits in the input for them.
- Every run and every sent prompt spends the limit of the subscription it runs on. One good question beats three quick ones.

## Before the call

1. **Agent and subscription.** Take the agent the user named. Call `list_targets` when they name a subscription, a server or a
   launch configuration, or when the defaults do not fit; otherwise leave these out. A subscription with a `server` works
   there, in that server's copy of the folder: use one only when the user asks for it.
2. **Folder.** The full path of an existing folder, usually the project's root.
3. **What it may change.** Another agent works by its own settings, not by yours, and may edit files. When only an opinion is
   wanted, pick a configuration that cannot change anything (plan, read-only) if `list_targets` has one, and say in the prompt
   that nothing may be changed.

## Write the prompt

The other agent sees nothing of this conversation, and in a headless run it can ask nobody. What you leave out it will guess.
Write in the user's language and cover:

- the goal, and what it is for;
- where things are: full paths, the branch, how to build and test;
- what is already known: decisions, what was tried and why it failed;
- what is still open: an opened session can ask the user, so say what to ask instead of deciding it for them; for a run
  without a terminal say what to assume;
- what must not be touched;
- what the result should look like, and how to check it.

Keep keys, passwords and personal data out: prompts stay in the agent's session files. Give one task to one session.

Too little: "Fix the login bug we talked about."

Enough: "In /home/user/projects/site the login page answers 500 after a password reset. The cause is narrowed down to
`src/auth/reset.ts`: the token is deleted before the session is saved. Fix the order there and add a test to
`tests/auth/reset.test.ts`. Do not change the database schema. `npm test` must pass. Report what you changed and why."

## After the call

- **The answer of `open_session` says where the prompt is.** Tell the user which session you opened, on which subscription, and
  whether the prompt waits for them or was sent.
- **The prompt still waits**: the other agent asks the user something first (trust the folder, sign in, an update). It gets the
  prompt once they have answered. Do not open a second session: there would be two.
- **The prompt did not get in**: show the user its text, so that they can paste it.
- **`run_headless` gives a run's id instead of an answer**: the run goes on. Do something useful, then call
  `headless_result`, which waits up to 45 seconds itself. End a run nobody needs any more with `stop_headless`.
- **An answer is another model's opinion.** Check its claims against the code before you build on them. Tell the user what the
  other agent said, what you verified and where you disagree.
- **A run that could change files**: look at the diff before you report.

## When a call is refused

The message says why. Do not repeat the same call.

| The message | What to do |
|---|---|
| the agent has no token, its token was deleted, or something is not allowed | tell the user: Settings > Agents > MCP server in the app. You see a change in a new session only |
| the app is not running | ask the user to start Agents Toolkit |
| a limit is reached: 5 opened sessions in 10 minutes, 3 runs at once, 20 runs an hour | tell the user, go on yourself or wait |
| the folder has no copy on that server | ask the user to start an agent there in that folder once from the app |
| a run cannot start other agents | you are inside a run: do the work yourself |
