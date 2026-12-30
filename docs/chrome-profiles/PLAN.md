# A browser profile per Claude subscription (Claude in Chrome)

Claude in Chrome connects to the Claude Code session signed in to the same claude.ai account and organization: both
sides meet at Anthropic's relay (`bridge.claudeusercontent.com`), and a connection made for another account is closed
(<https://code.claude.com/docs/en/chrome.md>). The extension has one sign-in per browser profile, so each Claude
subscription with an account of its own needs a profile of its own whose extension is signed in to that account. This
plan lets the tray keep that link: a browser profile chosen per subscription, opened from the tray, and Claude Code
started with the browser tools on. Nothing about the pairing itself changes: the relay does it. Codex and Antigravity
subscriptions get the same field and Open browser, as a convenience only (below).

## What was checked (Windows, Claude Code 2.1.347)

- Two subscriptions (the main one and a folder one, `CLAUDE_CONFIG_DIR`, different accounts), two Chrome profiles,
  each with the extension signed in to one of the accounts. Two `claude -p "<prompt>" --chrome` sessions started at
  once, each opening a marked URL: each URL landed in the history of its own account's profile only.
- There is one native messaging host per OS user (`com.anthropic.claude_code_browser_extension`; on Windows the
  manifest in `%APPDATA%\Claude Code\ChromeNativeHost`, registered for Chrome, Edge, Chromium and Brave). Every
  `--chrome` session points it at `<its config folder>/chrome/chrome-native-host.*`, a wrapper with the same content
  (`claude --chrome-native-host`, no config folder). The last session started wins; the pairing does not depend on it.
- `claude setup-token` and API keys turn the browser integration off (the docs), one more reason for folder
  subscriptions.
- macOS (Chrome 2026, Claude Code 2.1.339 not signed in): the profiles are in `~/Library/Application Support/Google/Chrome`
  (`Local State`), the app in `/Applications/Google Chrome.app`; Claude Code's manifests are in the `NativeMessagingHosts`
  folders of Chrome and Edge and point at `~/.claude/chrome/chrome-native-host`. `open -na "/Applications/Google
  Chrome.app" --args --profile-directory=Default <url>` opened the page in that profile.
- Not checked: the pairing with two accounts on macOS and Linux (the relay is the same; the ports follow Windows);
  Linux's paths live; a session on a remote server driving a browser here.

## Codex and Antigravity (read, not checked)

- **Codex**: OpenAI's Chrome extension (Chrome, Edge, Brave, Opera, Vivaldi) is set up from the ChatGPT desktop app
  (Settings › Computer Use) and works from it (<https://learn.chatgpt.com/docs/chrome-extension>). The CLI is not
  covered by the docs; in <https://github.com/openai/codex/issues/22164> CLI 0.134–0.135 could not reach the extension
  and one user drove it from CLI 0.163 after two local repairs. The link is local (native messaging host
  `com.openai.codexextension`, a socket, a "trusted browser service"), not the ChatGPT account; the docs only say to
  use the profile the extension is installed in, the active one. Several accounts or `CODEX_HOME` folders: not covered.
- **Antigravity CLI**: `/browser` attaches Chrome DevTools MCP to a Chrome 144+ that is already running with remote
  debugging allowed (`chrome://inspect/#remote-debugging`); it does not start Chrome, is not tied to the agy account
  ("Chrome doesn't need to be signed in"), uses whatever profile that Chrome runs, and keeps one debugging connection
  per instance (<https://antigravity.google/docs/commands/browser/>, <https://antigravity.google/docs/browser/>). The
  arguments are fixed (`--autoConnect`); a setting for the profile, port or user data folder is an open request
  (<https://github.com/google-antigravity/antigravity-cli/issues/1217>).

So the account-to-profile link the relay gives Claude has no counterpart: for Codex it would need the CLI to work with
the extension at all, for Antigravity a setting that does not exist yet.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | A subscription of this computer, of any agent, can have a browser profile: browser (Chrome or Edge) and profile folder (`Default`, `Profile 2`, …). Stored per machine and subscription like a launch method (table `browser_profiles`, schema 9). | The extension's sign-in lives in a profile; the tray only remembers which profile belongs to which subscription. All agents: the user's choice, so a subscription's own browser is one click away even where the agent does not use it. |
| 2 | The profiles offered are read from the browser's `Local State` (`profile.info_cache`: folder and display name), each marked when the extension (`fcoeoabgfenejglbffodgkkbkcdhcgfn`) is installed in it. The extension's own sign-in cannot be read; the page says which account to sign in with. | Documented browser files, nothing written to them. Only Chrome and Edge are supported by Claude Code; other Chromium browsers later if asked. |
| 3 | **Open browser** on a subscription (the card's tile menu, Settings › Subscriptions): the browser started with `--profile-directory=<folder>`. | One click to the right profile, for the extension's sign-in or to watch the agent work. |
| 4 | **New profile** (Settings and the Add subscription window, after Claude's sign-in): the browser started with a new folder `AgentsToolkit-<subscription id>` and the extension's store page; the profile is chosen for the subscription. | The steps the check took by hand; the display name stays the browser's ("Person 2"), renamed in the browser. |
| 5 | A subscription with a profile starts Claude Code with the browser tools on: the tray sets `CLAUDE_CODE_ENABLE_CFC=1` (shown in Set by the tray, reserved). A launch configuration can still pass `--no-chrome`, which wins. | Chosen over a separate switch and over leaving it to launch configurations: no flag in every configuration; the docs give the variable precedence over the settings and below the flags. |
| 6 | Removing a Claude folder: if the native host manifest points into it, it is pointed back at the main folder's wrapper (`~/.claude/chrome/…`) when that exists; otherwise left for the next `--chrome` session to rewrite. | Otherwise the browser launches a missing wrapper until some session starts with Chrome. |
| 7 | Server subscriptions: no browser profile in this plan. | Not checked whether a server session drives a local browser; a spike first. |
| 8 | Codex and Antigravity: the profile is only opened by the tray; the page says their agent does not have to work in it (Codex: the extension's active profile, Antigravity: the Chrome running with remote debugging). Nothing is set at their launch. | Neither links a browser to an account (above); a setting that pretended to would mislead. |

## Steps

Windows first (steps 1–4), then the ports (5, 6) by the same design. Done: steps 1–6 (Windows with e2e SUB-46; macOS
and Linux with unit tests, their e2e and the live pairing with two accounts not run); step 0 only in part (macOS's
folders and the open command, above).

0. **Spikes**: the Windows check repeated on the Mac (Chrome profiles, two sessions at once) and on the App Sandbox
   Ubuntu VM (Chrome or Chromium installed there; the extension's sign-in needs the user). The manifest's place and
   rewrite on both.
1. **Domain and storage**: `BrowserProfile` (browser, folder), `AppConfig` per machine and subscription, table
   `browser_profiles`, migration, schema 9.
2. **Core**: `BrowserProfiles` per OS (where `Local State` is, the extension mark, open, new profile; Windows: the
   browser's App Paths entry; macOS: `open -na "<app>" --args`; Linux: `google-chrome` / `microsoft-edge` on PATH);
   `CLAUDE_CODE_ENABLE_CFC` in `ClaudeCommand` and `TrayVariables`; the manifest fix on folder removal.
3. **API**: `browsers.profiles`, `subscriptions.setBrowserProfile`, `launch.openBrowser`, `launch.newBrowserProfile`;
   `docs/protocol`.
4. **Windows client**: Settings › Subscriptions (a Browser field under the table for the selected Claude row, Open
   browser, New profile), the tile menu's Open browser, the Add subscription window's last step; texts EN/RU; tests;
   e2e with a browser stand-in in the sandbox (a `Local State` fixture, an executable that records its arguments).
5. **macOS client**, built and tested on the Mac.
6. **Linux client**, tested on the App Sandbox Ubuntu VM.
7. **Docs**: README, AGENTS.md, test plans of the three OSes, CHANGELOG, wiki.
