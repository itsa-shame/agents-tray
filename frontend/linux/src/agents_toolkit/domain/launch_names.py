"""The names an agent's process is started with by the tray: the variables it sets and the flag it adds
(Domain/Agents/AgentLaunchNames.cs). The launch configuration rules keep them out of a configuration."""

from __future__ import annotations

CLAUDE_TOKEN_VARIABLE = "CLAUDE_CODE_OAUTH_TOKEN"
"""Claude Code's token variable: cleared for every launch, since a token inherited from the environment would take the
place of the subscription's own sign-in."""

CLAUDE_CONFIG_DIR_VARIABLE = "CLAUDE_CONFIG_DIR"
"""The configuration folder of a Claude subscription besides the main one."""

CLAUDE_CHROME_VARIABLE = "CLAUDE_CODE_ENABLE_CFC"
"""Claude Code's switch for Claude in Chrome (`1`: on), set for a subscription with a browser profile; a
configuration's `--no-chrome` still wins."""

TRAY_ACCOUNT_VARIABLE = "AGENTS_TOOLKIT_ACCOUNT"
"""The subscription a Claude session runs under, read back by the status line."""

CODEX_HOME_VARIABLE = "CODEX_HOME"
"""The Codex folder of a subscription besides the main one."""

SSH_VARIABLE = "SSH_CONNECTION"
"""What Antigravity reads as an SSH session, so it keeps the login in a file in its folder instead of the one keyring
entry every agy of the user shares: a loopback "client port server port" as sshd sets it."""

SSH_VALUE = "127.0.0.1 0 127.0.0.1 22"

GEMINI_DIR_FLAG = "--gemini_dir"
"""Antigravity's flag for its folder (~/.gemini by default); not in its help, but parsed."""

AGY_AUTO_UPDATE_VARIABLE = "AGY_CLI_DISABLE_AUTO_UPDATE"
"""The variable that stops the Antigravity CLI's own updates (the update freeze)."""
