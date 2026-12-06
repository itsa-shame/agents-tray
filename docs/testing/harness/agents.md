# The agents: where they install from and what they send

What the real Claude Code, Codex CLI and Antigravity CLI do, and how much of it the stand-ins
(`src\AgentsTray.Sandbox`) and the hub (`tests/e2e/services/hub/net/sources` for the install sources, `tests/e2e/services/hub/net/backends` for the backends)
reproduce. Facts as of December 2026, from the vendors'
docs and install scripts, Codex's public source, and — where marked *binary* — URL strings found in the released
executables (not documented by the vendor). Links: Claude Code [setup](https://code.claude.com/docs/en/setup),
[network](https://code.claude.com/docs/en/network-config), [data usage](https://code.claude.com/docs/en/data-usage);
Codex [README](https://github.com/openai/codex), [config](https://learn.chatgpt.com/docs/config-file/config-reference);
Antigravity [install](https://antigravity.google/docs/install?tab=cli), [status line](https://antigravity.google/docs/cli/statusline/),
[enterprise](https://antigravity.google/docs/enterprise).

Every HTTPS call of a stand-in, an emulated install script, npm and the app goes to the hub under its own host
(`https://H/P` → `<hub>net/H/P`), is answered there and recorded in `sink.jsonl`. Where the real agent honours an
override (`ANTHROPIC_BASE_URL`, Codex's `chatgpt_base_url` / `openai_base_url`), the stand-in honours it too.

Every download is the sandbox emulator built for the version asked for: it ends with `#sandbox-emulator version=<v>`
after a little padding, and reads its version from there, as a real binary carries its own.

The package managers: **npm** is the real npm (a copy of the Node.js the harness runs on), its registry the hub's copy of
`registry.npmjs.org` (`~/.npmrc`): the package's document (the same one for npm's abbreviated and full forms) and its
tarball (`package/package.json`, `package/bin/<command>(.exe)` = the stand-in). The real packages run a Node launcher and
bring the native binary in a per-platform optional dependency; the stand-in package carries the binary itself, which
npm's shim runs as any program that is no JavaScript. **WinGet** is played by the stand-in (the real one installs into
the user's own profile and registry): version list `cdn.winget.microsoft.com/cache/packages/<id>/versionData.mszyml` →
merged manifest at its path → the installer it names, sha256 checked → portable install in `WinGet\Packages\<id>_…`, its
command linked in `WinGet\Links`. The real client first syncs an index (`source2.msix`), puts hashes in both paths and
reads the version list compressed; the hub serves plain YAML and has no index. **Homebrew** comes with the macOS and
Linux runs (phase 6).

## Claude Code

### Install

| Channel | Real | Emulated |
|---|---|---|
| Native script | `claude.ai/install.{ps1,sh,cmd}` → 302 → `downloads.claude.ai/claude-code-releases/bootstrap.*`; argument `latest` (default), `stable` or a version → `…/{latest,stable}` (a version) → `…/<v>/manifest.json` (sha256 per platform) → `…/<v>/<platform>/claude(.exe)` staged in `~/.claude/downloads` → the binary's `claude install`: `~/.local/share/claude/versions/<v>`, launcher `~/.local/bin/claude` (a copy on Windows, a link elsewhere) | ✅ the same chain and layout; the download is the stand-in (`claude-<v>-<platform>.exe`), its `install` places itself |
| `claude install <version>` | the launcher fetches the version's manifest and binary, keeps it in `versions/<v>`, replaces the launcher (a switch from the tray runs this) | ✅ the same requests; a running launcher is moved aside, then replaced |
| npm | `@anthropic-ai/claude-code` + a per-platform optional dependency with the native binary | ✅ the real npm from the hub's registry; the package carries the binary itself |
| WinGet | `Anthropic.ClaudeCode`, portable, from `downloads.claude.ai/claude-code-releases/<v>/win32-<arch>/claude.exe` | ✅ the stand-in from the hub's copy of the source |
| Homebrew | cask `claude-code`, from the same bucket | ❌ (phase 6) |
| apt / dnf / apk | `downloads.claude.ai/claude-code/{apt,rpm,apk}/{stable,latest}` | ❌ |
| Self-update | background updater on `downloads.claude.ai` (its channel: `autoUpdatesChannel`); `DISABLE_AUTOUPDATER`, `DISABLE_UPDATES`, also in the settings' `env` | ✅ a native install at the start of a session: `…/latest` (or `stable`), and a newer version installed as by `claude install`; same switches. npm and package-manager installs: not updated |

### Outbound traffic

| What | Real | Default / switched off by | Emulated |
|---|---|---|---|
| Model | `POST api.anthropic.com/v1/messages?beta=true`, streamed; subscription token as bearer, or `x-api-key` | always; `ANTHROPIC_BASE_URL` redirects | ✅ request with `anthropic-version`/`anthropic-beta`; the hub streams the reply |
| Subscription limits | `anthropic-ratelimit-unified-{5h,7d}-{utilization,reset}`, `-status`, `-representative-claim` on every reply → status line `rate_limits.{five_hour,seven_day}.{used_percentage,resets_at}` | always (Pro/Max/Ultra) | ✅ the hub sends them from `hub.backends.claude`; the emulator hands them to the status line |
| Usage page | `GET api.anthropic.com/api/oauth/usage` (*binary*) | on `/usage` | ✅ served, not called by the emulator |
| Event telemetry | `POST api.anthropic.com/api/event_logging/v2/batch` (path *binary*), `tengu_*` events | on; off with `DISABLE_TELEMETRY` (any value), `DO_NOT_TRACK`, `CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC` | ✅ `tengu_init`, `tengu_api_success`, `tengu_exit`, same switches |
| Operational logs | `POST http-intake.logs.us5.datadoghq.com/api/v2/logs` | same switches | ✅ one log line per event |
| Error reports | `browser-intake-us5-datadoghq.com/api/v2/logs` (some plans, gated) | `DISABLE_ERROR_REPORTING` | ❌ |
| Feature flags, fast-mode check, WebFetch preflight | `api.anthropic.com` | various | ❌ |
| Sign-in | `claude.ai` / `claude.com` authorize, `platform.claude.com` token | at login | `setup-token` only: prints the authorize URL, exchanges a code pasted on its input at `POST platform.claude.com/v1/oauth/token` and prints the long-lived `sk-ant-oat01-…` token; closed input cancels it. `/login` ❌ |
| Updates, plugins, release notes | `downloads.claude.ai`, `github.com`, `raw.githubusercontent.com`, `storage.googleapis.com` | on; nonessential-traffic switch | ❌ |

## Codex CLI

### Install

| Channel | Real | Emulated |
|---|---|---|
| Standalone script | `chatgpt.com/codex/install.{ps1,sh}` → 302 → `releases.openai.com/codex/install.*` → `…/channels/latest` (or `CODEX_RELEASE`) → `…/releases/<v>/codex-package_SHA256SUMS` → `…/releases/<v>/codex-package-<target>.tar.gz` (GitHub releases as fallback) → `CODEX_HOME/packages/standalone/releases/<v>`, `current` link; Windows `%LOCALAPPDATA%\Programs\OpenAI\Codex\bin` a junction into it, Unix `~/.local/bin/codex` | ✅ the same chain, a real tar.gz (`codex-package.json`, `bin/codex(.exe)`), the same junctions / links |
| npm | `@openai/codex` + `@openai/codex@<v>-<platform>` with the native binary under `vendor/` | ✅ the real npm from the hub's registry; the package carries the binary itself |
| WinGet | `OpenAI.Codex`: a zip release asset `github.com/openai/codex/releases/download/rust-v<v>/codex-<target>.exe.zip` holding the portable `codex-<target>.exe`, alias `codex` | ✅ the stand-in, the same asset and layout |
| Homebrew | cask `codex` from GitHub release assets | ❌ (phase 6) |
| Update check | `GET api.github.com/repos/openai/codex/releases/latest` at most every 20 h; `check_for_update_on_startup = false` | ✅ at start, same switch |

### Outbound traffic

| What | Real | Default / switched off by | Emulated |
|---|---|---|---|
| Model, ChatGPT sign-in | `POST chatgpt.com/backend-api/codex/responses` (SSE) | always; `chatgpt_base_url` | ✅ with `originator`, `session_id`, `chatgpt-account-id` |
| Model, API key | `POST api.openai.com/v1/responses` | with an API key; `openai_base_url` (config, not an env var) | ✅ |
| Limits | headers `x-codex-{primary,secondary}-{used-percent,window-minutes,reset-at}` and the in-stream `codex.rate_limits` event (plan) → rollout `token_count.rate_limits` | always | ✅ from `hub.backends.codex` |
| Usage | `GET chatgpt.com/backend-api/wham/usage` | on demand | ✅ served, not called |
| Analytics | `POST chatgpt.com/backend-api/codex/analytics-events/events` | on; `[analytics] enabled = false` | ✅ one event per turn |
| Metrics | `POST ab.chatgpt.com/otlp/v1/metrics` (OTLP JSON, `statsig-api-key`) | on in release builds; same switch | ✅ |
| Feedback | Sentry `o33249.ingest.us.sentry.io` on `/feedback` | user-initiated; `[feedback] enabled = false` | ❌ |
| Sign-in | `auth.openai.com` OAuth / device code | at login | ✅ `codex login`: the login server's lines, then (no browser) `POST auth.openai.com/oauth/token`; `auth.json` in CODEX_HOME with the tokens and the account id from the id token's claims (plan from `hub.backends.codex`). Device code ❌. The harness writes `auth.json` for an installed Codex unless the test leaves it `signedOut` |
| App-server daemon, plugins, remote control | its update loop re-runs the installer; `github.com/openai/plugins`; `wss://chatgpt.com/…/remote/control` | various | ❌ |

## Antigravity CLI

### Install

| Channel | Real | Emulated |
|---|---|---|
| Script | `antigravity.google/cli/install.{ps1,sh,cmd}` → `antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/<os>_<arch>.json` (`version`, `url`, `sha512`) → `storage.googleapis.com/antigravity-public/antigravity-cli/<v>-<build>/<os-arch>/cli_<os>_<arch>{.exe,.tar.gz}` staged in `~/.cache/antigravity/staging` → `agy install`: `%LOCALAPPDATA%\agy\bin\agy.exe`, Unix `~/.local/bin/agy` | ✅ the same chain and layout (Windows the bare .exe, Unix a tar.gz) |
| GitHub releases | `github.com/google-antigravity/antigravity-cli/releases/download/…` | ❌ |
| WinGet | `Google.AntigravityCLI`, portable `cli_windows_<arch>.exe` from the same storage, alias `agy`; winget-pkgs' manifests are also where the tray finds older builds | ✅ the stand-in; winget-pkgs' listing and installer manifests served for the versions page |
| Homebrew | cask `antigravity-cli` (sets `AGY_CLI_DISABLE_AUTO_UPDATE=true`), from the same storage | ❌ (phase 6) |
| Self-update | background updater, 15-minute debounce; `AGY_CLI_DISABLE_AUTO_UPDATE=true` | ✅ one manifest check at start, same switch |

### Outbound traffic

| What | Real | Default / switched off by | Emulated |
|---|---|---|---|
| Plan | `POST cloudcode-pa.googleapis.com/v1internal:loadCodeAssist` (host documented, method *binary*) | at start | ✅ → status line `plan_tier` |
| Model | `POST cloudcode-pa.googleapis.com/v1internal:streamGenerateContent?alt=sse` (*binary*); business accounts `businessaicode.googleapis.com`; API key mode the Gemini API (`GOOGLE_GEMINI_BASE_URL`) | always | ✅ Code Assist only |
| Quota | per-model buckets → status line `quota.{bucket}.{remaining_fraction,reset_time}`; endpoint `v1internal:retrieveUserQuota` (*binary*, as Google's Code Assist clients use) | after turns, `/usage` | ✅ from `hub.backends.agy` |
| Usage statistics | host undocumented; Clearcut `POST play.googleapis.com/log` (*binary*) | user's choice per account, always off for business accounts; `/config` | ✅ `agy_cli_session_start`, `agy_cli_api_response`; off with `disable_telemetry` or `--disable-telemetry` |
| Status line | the `statusLine.command` from `antigravity-cli/settings.json`, through `cmd /c` / `sh -c`, on every state change | when configured | ✅ (the app's CLI finds agy above it) |
| Sign-in | Google OAuth (`accounts.google.com` consent, `oauth2.googleapis.com/token`); in an SSH session (`SSH_CONNECTION`) the login goes to `antigravity-cli/antigravity-oauth-token` in its folder, else to the credential store | at start without a login | ✅ on start when its folder has no token file: (no browser) `POST oauth2.googleapis.com/token`, the token file written, then the session. The harness writes the token file unless the test leaves agy `signedOut` |
| Remote control, web fetch, feedback survey | `antigravity.google.com`, Google's fetch service | various | ❌ |

## What a live recording shows

One run of each agent through Burp (README, "Recording through Burp"), signed in with a subscription, the prompt
`Reply with exactly one word: ready`; Linux, December 2026: Claude Code 2.1.332, Codex 0.172.0, Antigravity CLI 1.5.25
(Claude Code and Codex also on Windows 11). The fixtures are in `tests/e2e/recorded`. A different plan, account type or
build may call other hosts; the tables above are the documented and *binary* view, this is what went over the wire.

### Channels

Every channel is HTTPS (TLS) to the vendor; no agent used another protocol or port.

| Agent | Host | What | Protocol |
|---|---|---|---|
| Claude Code | `api.anthropic.com` | `POST /v1/messages?beta=true`: the model turn | SSE, gzip |
| | | `GET /api/claude_cli/bootstrap`, `/api/oauth/account/settings`, `/api/oauth/organizations/<org>/{plugins/list-plugins, marketplaces, skills/list-skills, referral/eligibility}`, `/api/organizations/<org>/model_selector/cc`, `/api/claude_code_penguin_mode`, `/api/directory/server-urls`, `/v1/mcp_servers` (the account's claude.ai connectors) | REST, JSON |
| | | `POST /api/eval/sdk-<client key>`: feature flags, evaluated for attributes of the account and device | REST, JSON |
| | | `POST /api/event_logging/v2/batch`: events | REST, JSON |
| | `mcp-proxy.anthropic.com` | `POST /v1/mcp/<server>`: the claude.ai connectors (MCP, JSON-RPC) | SSE answers, gzip |
| | `http-intake.logs.us5.datadoghq.com` | `POST /api/v2/logs`: operational logs | REST, JSON |
| | `platform.claude.com` | `POST /v1/oauth/token`: a new access token when the old one has expired | REST, JSON |
| Codex | `chatgpt.com` | `GET /backend-api/codex/responses` upgraded to a WebSocket: the model turn (`response.create` from the agent; `response.*` events, `codex.rate_limits`, `codex.response.metadata` from the backend) | WebSocket, JSON messages |
| | | `GET /backend-api/codex/models`, `/backend-api/wham/accounts/check`, `/backend-api/wham/settings/user`, `/backend-api/ps/plugins/{installed, suggested/codex, tooling-state/…}`; `POST /backend-api/ps/mcp` (plugins' MCP) | REST, JSON |
| | | `POST /backend-api/codex/analytics-events/events`: analytics | REST, JSON |
| | `ab.chatgpt.com` | `POST /otlp/v1/metrics`: metrics | OTLP JSON, zstd |
| Antigravity CLI | `daily-cloudcode-pa.googleapis.com` | `POST /v1internal:{loadCodeAssist, fetchAdminControls, fetchUserInfo, retrieveUserQuotaSummary, fetchAvailableModels, listExperiments, writeTrajectoryAcls}` | REST, JSON |
| | | `POST /v1internal:streamGenerateContent?alt=sse`: the model turn | SSE |
| | `aicode.googleapis.com` | `GET /v1alpha:fetchConfig`, `/v1alpha:fetchLicenses` (the account's licence) | REST, JSON |
| | `www.googleapis.com`, `lh3.googleusercontent.com` | `GET /oauth2/v2/userinfo`: the Google profile; the avatar | REST |
| | `play.googleapis.com` | `POST /log`: usage statistics (Clearcut) | protobuf, gzip |
| | `antigravity-cli-auto-updater-…run.app` | `GET /manifests/<os>_<arch>.json`: the update check, without a token | REST, JSON |

Differences from the tables above and from the stand-ins: Codex's model turn is a WebSocket session, not a `POST` with
SSE; the Antigravity CLI used the `daily-cloudcode-pa` host and `retrieveUserQuotaSummary` (the stand-in:
`cloudcode-pa`, `retrieveUserQuota`), and also called `aicode.googleapis.com` and the Google profile.

### Sign-in on the wire

| Agent | How requests authenticate |
|---|---|
| Claude Code | OAuth 2.0 bearer access token of the claude.ai sign-in (`authorization: Bearer …`; an `oauth` entry in `anthropic-beta` on the model, flag, event and bootstrap calls) on every account call to `api.anthropic.com` and `mcp-proxy`, events included; the organisation in the path or `x-organization-uuid`. The public connector directory (`/api/directory/server-urls`) goes without a token. An expired token is refreshed with the refresh token at `platform.claude.com/v1/oauth/token`. Datadog takes a client key shipped in the program (`dd-api-key`), no user token |
| Codex | OAuth bearer access token of the ChatGPT sign-in (`auth.json`) with `chatgpt-account-id` on every `chatgpt.com` call including the WebSocket upgrade, and the cookies the backend set earlier in the session. Metrics take a shipped client key (`statsig-api-key`), no user token |
| Antigravity CLI | Google OAuth 2.0 bearer access token (from the desktop keyring, or the token file under SSH) on every Google call except the avatar; `auth_method=consumer` in the user agent. The update check goes without a token |

### Device identification

| Agent | What identifies the device | Where it goes |
|---|---|---|
| Claude Code | A random 64-hex id kept in `~/.claude.json` as `userID` | `metadata.user_id` of every model request (a JSON string: `device_id`, `account_uuid`, `session_id`), `device_id` of every event, `deviceID` in the feature-flag attributes. (`machineID` in the same file was not sent) |
| | The environment | Headers `x-stainless-os`, `-arch`, `-runtime`, `-runtime-version`, `user-agent: claude-cli/<v> (external, sdk-cli)`; events `env.platform`, `arch`, `linux_distro_id`, `linux_distro_version`, `linux_kernel`; logs the same plus process metrics |
| | The account and session | `account_uuid`, `organization_uuid` (events, flags), session id per run (`x-claude-code-session-id`) |
| Codex | A random UUID kept in `~/.codex/installation_id` | `x-codex-installation-id` and `installation_id` in the client metadata of every turn |
| | The environment | `user-agent: codex_exec/<v> (<OS> <version>; <arch>) <terminal>` on every call (for example `Ubuntu 26.4.0; x86_64`); analytics `runtime_os`, `runtime_os_version`, `runtime_arch`, the client name |
| | The account and session | `chatgpt-account-id` on every call; `session-id`, `thread-id`, turn ids, `x-codex-window-id` |
| Antigravity CLI | A random UUID kept in `~/.gemini/antigravity-cli/installation_id` | `installation_id` in the usage statistics |
| | The environment | `user-agent: antigravity/cli/<v> (aidev_client; os_type=<os>; arch=<arch>; cl=<build>; auth_method=consumer)` on every Code Assist call; the statistics carry product, version, OS and architecture |
| | The account and session | The Google account behind the token; per run a numeric `sessionId` and cascade / trajectory ids in the model request's labels |

None of the three sent the machine's host name, its user name or a hardware id in these runs; the device is the random id
each agent created on first run, with OS, version and architecture beside it.

## Not reproduced yet

Homebrew and system-package installs, the macOS and Linux terminals (phase 6); Claude's updates of npm and
package-manager installs, the agy updater's own download; Claude's `/login` and Codex's device code; error
reporting, feature flags, feedback uploads, plugins and remote control. The stand-ins send these when a test needs
them; until then a call to one of those hosts from the app shows up as a 404 in `sink.jsonl`.
