# The agents: where they install from and what they send

What the real Claude Code, Codex CLI and Antigravity CLI do, and how much of it the emulators
(`tests\AgentsTray.Emulators`) and the hub (`tests/e2e/lib/net`) reproduce. Facts as of December 2026, from the vendors'
docs and install scripts, Codex's public source, and — where marked *binary* — URL strings found in the released
executables (not documented by the vendor). Links: Claude Code [setup](https://code.claude.com/docs/en/setup),
[network](https://code.claude.com/docs/en/network-config), [data usage](https://code.claude.com/docs/en/data-usage);
Codex [README](https://github.com/openai/codex), [config](https://learn.chatgpt.com/docs/config-file/config-reference);
Antigravity [install](https://antigravity.google/docs/install?tab=cli), [status line](https://antigravity.google/docs/cli/statusline/),
[enterprise](https://antigravity.google/docs/enterprise).

Every HTTPS call of an emulator, an emulated install script and the app goes to the hub under its own host
(`https://H/P` → `<hub>net/H/P`), is answered there and recorded in `sink.jsonl`. Where the real agent honours an
override (`ANTHROPIC_BASE_URL`, Codex's `chatgpt_base_url` / `openai_base_url`), the emulator honours it too.

## Claude Code

### Install

| Channel | Real | Emulated |
|---|---|---|
| Native script | `claude.ai/install.{ps1,sh,cmd}` → 302 → `downloads.claude.ai/claude-code-releases/bootstrap.*`; argument `latest` (default), `stable` or a version → `…/{latest,stable}` (a version) → `…/<v>/manifest.json` (sha256 per platform) → `…/<v>/<platform>/claude(.exe)` staged in `~/.claude/downloads` → the binary's `claude install`: `~/.local/share/claude/versions/<v>`, launcher `~/.local/bin/claude` (a copy on Windows, a link elsewhere) | ✅ the same chain and layout; the download is the emulator (`claude-<v>-<platform>.exe`), its `install` places itself |
| npm | `@anthropic-ai/claude-code` + a per-platform optional dependency with the native binary | ❌ (phase 3) |
| Homebrew / WinGet | cask `claude-code` / `Anthropic.ClaudeCode`, both downloading from `downloads.claude.ai/claude-code-releases/<v>/<platform>/claude` | ❌ |
| apt / dnf / apk | `downloads.claude.ai/claude-code/{apt,rpm,apk}/{stable,latest}` | ❌ |
| Self-update | background updater on `downloads.claude.ai`; `DISABLE_AUTOUPDATER`, `DISABLE_UPDATES` | ❌ |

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
| Sign-in | `claude.ai` / `claude.com` authorize, `platform.claude.com` token | at login | ❌ (phase 4: `setup-token`) |
| Updates, plugins, release notes | `downloads.claude.ai`, `github.com`, `raw.githubusercontent.com`, `storage.googleapis.com` | on; nonessential-traffic switch | ❌ |

## Codex CLI

### Install

| Channel | Real | Emulated |
|---|---|---|
| Standalone script | `chatgpt.com/codex/install.{ps1,sh}` → 302 → `releases.openai.com/codex/install.*` → `…/channels/latest` (or `CODEX_RELEASE`) → `…/releases/<v>/codex-package_SHA256SUMS` → `…/releases/<v>/codex-package-<target>.tar.gz` (GitHub releases as fallback) → `CODEX_HOME/packages/standalone/releases/<v>`, `current` link; Windows `%LOCALAPPDATA%\Programs\OpenAI\Codex\bin` a junction into it, Unix `~/.local/bin/codex` | ✅ the same chain, a real tar.gz (`codex-package.json`, `bin/codex(.exe)`), the same junctions / links |
| npm | `@openai/codex` + `@openai/codex@<v>-<platform>` with the native binary under `vendor/` | ❌ (phase 3) |
| Homebrew / WinGet | cask `codex` / `OpenAI.Codex` from GitHub release assets | ❌ |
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
| Sign-in | `auth.openai.com` OAuth / device code | at login | ❌ (the harness writes `auth.json`) |
| App-server daemon, plugins, remote control | its update loop re-runs the installer; `github.com/openai/plugins`; `wss://chatgpt.com/…/remote/control` | various | ❌ |

## Antigravity CLI

### Install

| Channel | Real | Emulated |
|---|---|---|
| Script | `antigravity.google/cli/install.{ps1,sh,cmd}` → `antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/<os>_<arch>.json` (`version`, `url`, `sha512`) → `storage.googleapis.com/antigravity-public/antigravity-cli/<v>-<build>/<os-arch>/cli_<os>_<arch>{.exe,.tar.gz}` staged in `~/.cache/antigravity/staging` → `agy install`: `%LOCALAPPDATA%\agy\bin\agy.exe`, Unix `~/.local/bin/agy` | ✅ the same chain and layout (Windows the bare .exe, Unix a tar.gz) |
| GitHub releases | `github.com/google-antigravity/antigravity-cli/releases/download/…` | ❌ |
| Homebrew / WinGet | cask `antigravity-cli` (sets `AGY_CLI_DISABLE_AUTO_UPDATE=true`) / `Google.AntigravityCLI`, from the same storage | ❌ |
| Self-update | background updater, 15-minute debounce; `AGY_CLI_DISABLE_AUTO_UPDATE=true` | ✅ one manifest check at start, same switch |

### Outbound traffic

| What | Real | Default / switched off by | Emulated |
|---|---|---|---|
| Plan | `POST cloudcode-pa.googleapis.com/v1internal:loadCodeAssist` (host documented, method *binary*) | at start | ✅ → status line `plan_tier` |
| Model | `POST cloudcode-pa.googleapis.com/v1internal:streamGenerateContent?alt=sse` (*binary*); business accounts `businessaicode.googleapis.com`; API key mode the Gemini API (`GOOGLE_GEMINI_BASE_URL`) | always | ✅ Code Assist only |
| Quota | per-model buckets → status line `quota.{bucket}.{remaining_fraction,reset_time}`; endpoint `v1internal:retrieveUserQuota` (*binary*, as Google's Code Assist clients use) | after turns, `/usage` | ✅ from `hub.backends.agy` |
| Usage statistics | host undocumented; Clearcut `POST play.googleapis.com/log` (*binary*) | user's choice per account, always off for business accounts; `/config` | ✅ `agy_cli_session_start`, `agy_cli_api_response`; off with `disable_telemetry` or `--disable-telemetry` |
| Status line | the `statusLine.command` from `antigravity-cli/settings.json`, through `cmd /c` / `sh -c`, on every state change | when configured | ✅ (the app's CLI finds agy above it) |
| Sign-in | Google OAuth (endpoints undocumented) | at login | ❌ (the harness writes the token file) |
| Remote control, web fetch, feedback survey | `antigravity.google.com`, Google's fetch service | various | ❌ |

## Not reproduced yet

npm, Homebrew, WinGet and system-package installs and the agents' self-updates (phase 3); sign-in flows and
`claude setup-token` (phase 4); error reporting, feature flags, feedback uploads, plugins and remote control; the
macOS and Linux terminals (phase 6). The emulators send these when a test needs them; until then a call to one of
those hosts from the app shows up as a 404 in `sink.jsonl`.
