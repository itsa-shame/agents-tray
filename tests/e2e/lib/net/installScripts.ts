/**
 * The agents' install scripts as the hub serves them: the steps of the real scripts (docs/testing/harness/agents.md),
 * on the hub's copies of the vendors' hosts (`<hub>net/<host>/…`), leaving the files where the real installers do.
 * PowerShell's backtick is avoided (this is a template literal); regexes are written for the script, not for TS.
 */
export function installScripts(hubUrl: string): Record<string, string> {
  const net = `${hubUrl}net`;
  return {
    'downloads.claude.ai/claude-code-releases/bootstrap.ps1': claudePs1(net),
    'downloads.claude.ai/claude-code-releases/bootstrap.sh': claudeSh(net),
    'releases.openai.com/codex/install.ps1': codexPs1(net),
    'releases.openai.com/codex/install.sh': codexSh(net),
    'antigravity.google/cli/install.ps1': agyPs1(net),
    'antigravity.google/cli/install.sh': agySh(net),
  };
}

/** Claude Code: `latest` (default), `stable` or a version → manifest → binary staged in ~/.claude/downloads → `claude install`. */
function claudePs1(net: string): string {
  return `# Claude Code bootstrap (end-to-end harness copy of downloads.claude.ai/claude-code-releases/bootstrap.ps1)
param([string]$Target = 'latest')
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$base = '${net}/downloads.claude.ai/claude-code-releases'
if ($Target -eq 'latest' -or $Target -eq 'stable') { $version = ([string](Invoke-RestMethod "$base/$Target")).Trim() } else { $version = $Target }
$platform = 'win32-x64'
$manifest = Invoke-RestMethod "$base/$version/manifest.json"
$downloads = Join-Path $env:USERPROFILE '.claude\\downloads'
New-Item -ItemType Directory -Force $downloads | Out-Null
$binary = Join-Path $downloads "claude-$version-$platform.exe"
Invoke-WebRequest "$base/$version/$platform/claude.exe" -OutFile $binary -UseBasicParsing
$actual = (Get-FileHash $binary -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actual -ne $manifest.platforms.$platform.checksum) { Remove-Item $binary; throw 'Checksum verification failed' }
Set-Content -Path "$binary.version" -Value $version -NoNewline
# The real binary is a console program, which & waits for; the emulator is a windowless one, which it would not.
$installer = Start-Process -FilePath $binary -ArgumentList 'install' -Wait -PassThru -NoNewWindow
if ($installer.ExitCode -ne 0) { throw "claude install failed ($($installer.ExitCode))" }
Remove-Item $binary, "$binary.version" -ErrorAction SilentlyContinue
Write-Output 'Installation complete!'
`;
}

function claudeSh(net: string): string {
  return `#!/bin/bash
# Claude Code bootstrap (end-to-end harness copy of downloads.claude.ai/claude-code-releases/bootstrap.sh)
set -e
TARGET="\${1:-latest}"
BASE="${net}/downloads.claude.ai/claude-code-releases"
case "$(uname -s)" in Darwin) os=darwin ;; Linux) os=linux ;; *) echo "Unsupported system" >&2; exit 1 ;; esac
case "$(uname -m)" in x86_64|amd64) arch=x64 ;; arm64|aarch64) arch=arm64 ;; *) echo "Unsupported CPU" >&2; exit 1 ;; esac
platform="$os-$arch"
if [ "$TARGET" = latest ] || [ "$TARGET" = stable ]; then version="$(curl -fsSL "$BASE/$TARGET")"; else version="$TARGET"; fi
expected="$(curl -fsSL "$BASE/$version/manifest.json" | grep -o '"checksum":"[0-9a-f]*"' | head -n 1 | cut -d '"' -f 4)"
mkdir -p "$HOME/.claude/downloads"
binary="$HOME/.claude/downloads/claude-$version-$platform"
curl -fsSL -o "$binary" "$BASE/$version/$platform/claude"
actual="$( (sha256sum "$binary" 2>/dev/null || shasum -a 256 "$binary") | cut -d ' ' -f 1)"
[ "$actual" = "$expected" ] || { rm -f "$binary"; echo "Checksum verification failed" >&2; exit 1; }
chmod +x "$binary"
printf '%s' "$version" > "$binary.version"
"$binary" install
rm -f "$binary" "$binary.version"
echo "Installation complete!"
`;
}

/**
 * Codex: CODEX_RELEASE or the latest channel → the release's SHA256SUMS → the package for this target, unpacked into
 * CODEX_HOME/packages/standalone/releases/<version>, `current` pointing at it, the user's bin linked to it.
 */
function codexPs1(net: string): string {
  return `# Codex installer (end-to-end harness copy of releases.openai.com/codex/install.ps1)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$base = '${net}/releases.openai.com/codex'
if ($env:CODEX_RELEASE) { $release = $env:CODEX_RELEASE } else { $release = ([string](Invoke-RestMethod "$base/channels/latest")).Trim() }
$target = 'x86_64-pc-windows-msvc'
$asset = "codex-package-$target.tar.gz"
$sums = [string](Invoke-RestMethod "$base/releases/$release/codex-package_SHA256SUMS")
$expected = ($sums -split '\\r?\\n' | Where-Object { $_ -like "*  $asset" } | Select-Object -First 1).Split(' ')[0]
if ($env:CODEX_HOME) { $codexHome = $env:CODEX_HOME } else { $codexHome = Join-Path $env:USERPROFILE '.codex' }
$standalone = Join-Path $codexHome 'packages\\standalone'
$releaseDir = Join-Path $standalone "releases\\$release"
$archive = Join-Path $env:TEMP $asset
Invoke-WebRequest "$base/releases/$release/$asset" -OutFile $archive -UseBasicParsing
$actual = (Get-FileHash $archive -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actual -ne $expected) { Remove-Item $archive; throw 'Checksum verification failed' }
New-Item -ItemType Directory -Force $releaseDir | Out-Null
tar -xzf $archive -C $releaseDir
if ($LASTEXITCODE -ne 0) { throw 'Could not unpack the package' }
Remove-Item $archive
$current = Join-Path $standalone 'current'
if (Test-Path $current) { [System.IO.Directory]::Delete($current) }
New-Item -ItemType Junction -Path $current -Target $releaseDir | Out-Null
$programs = Join-Path $env:LOCALAPPDATA 'Programs\\OpenAI\\Codex'
New-Item -ItemType Directory -Force $programs | Out-Null
$bin = Join-Path $programs 'bin'
if (Test-Path $bin) { [System.IO.Directory]::Delete($bin) }
New-Item -ItemType Junction -Path $bin -Target (Join-Path $current 'bin') | Out-Null
Write-Output "Codex $release installed."
`;
}

function codexSh(net: string): string {
  return `#!/bin/sh
# Codex installer (end-to-end harness copy of releases.openai.com/codex/install.sh)
set -e
BASE="${net}/releases.openai.com/codex"
release="$CODEX_RELEASE"
if [ "$1" = "--release" ]; then release="$2"; fi
[ -n "$release" ] || release="$(curl -fsSL "$BASE/channels/latest")"
case "$(uname -s)-$(uname -m)" in
  Linux-x86_64) target=x86_64-unknown-linux-musl ;; Linux-aarch64) target=aarch64-unknown-linux-musl ;;
  Darwin-arm64) target=aarch64-apple-darwin ;; Darwin-x86_64) target=x86_64-apple-darwin ;;
  *) echo "Unsupported platform" >&2; exit 1 ;;
esac
asset="codex-package-$target.tar.gz"
expected="$(curl -fsSL "$BASE/releases/$release/codex-package_SHA256SUMS" | grep " $asset$" | cut -d ' ' -f 1)"
codex_home="\${CODEX_HOME:-$HOME/.codex}"
release_dir="$codex_home/packages/standalone/releases/$release"
archive="\${TMPDIR:-/tmp}/$asset"
curl -fsSL -o "$archive" "$BASE/releases/$release/$asset"
actual="$( (sha256sum "$archive" 2>/dev/null || shasum -a 256 "$archive") | cut -d ' ' -f 1)"
[ "$actual" = "$expected" ] || { rm -f "$archive"; echo "Checksum verification failed" >&2; exit 1; }
mkdir -p "$release_dir"
tar -xzf "$archive" -C "$release_dir"
rm -f "$archive"
ln -sfn "$release_dir" "$codex_home/packages/standalone/current"
bin_dir="\${CODEX_INSTALL_DIR:-$HOME/.local/bin}"
mkdir -p "$bin_dir"
ln -sf "$codex_home/packages/standalone/current/bin/codex" "$bin_dir/codex"
echo "Codex $release installed."
`;
}

/** Antigravity CLI: the updater's manifest → the build on Google's storage, checked by sha512, staged → `agy install`. */
function agyPs1(net: string): string {
  return `# Antigravity CLI installer (end-to-end harness copy of https://antigravity.google/cli/install.ps1)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$manifest = Invoke-RestMethod '${net}/antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/windows_amd64.json'
$staging = Join-Path $env:USERPROFILE '.cache\\antigravity\\staging'
New-Item -ItemType Directory -Force $staging | Out-Null
$build = Join-Path $staging ($manifest.url -split '/' | Select-Object -Last 1)
Invoke-WebRequest ($manifest.url -replace '^https://', '${net}/') -OutFile $build -UseBasicParsing
$actual = (Get-FileHash $build -Algorithm SHA512).Hash.ToLowerInvariant()
if ($actual -ne $manifest.sha512) { Remove-Item $build; throw 'Checksum verification failed' }
Set-Content -Path "$build.version" -Value $manifest.version -NoNewline
$installer = Start-Process -FilePath $build -ArgumentList 'install' -Wait -PassThru -NoNewWindow
if ($installer.ExitCode -ne 0) { throw "agy install failed ($($installer.ExitCode))" }
Remove-Item $build, "$build.version" -ErrorAction SilentlyContinue
`;
}

function agySh(net: string): string {
  return `#!/bin/bash
# Antigravity CLI installer (end-to-end harness copy of https://antigravity.google/cli/install.sh)
set -e
case "$(uname -s)" in Darwin) os=darwin ;; Linux) os=linux ;; *) echo "Unsupported system" >&2; exit 1 ;; esac
case "$(uname -m)" in x86_64|amd64) arch=amd64 ;; arm64|aarch64) arch=arm64 ;; *) echo "Unsupported CPU" >&2; exit 1 ;; esac
manifest="$(curl -fsSL "${net}/antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/\${os}_\${arch}.json")"
version="$(printf '%s' "$manifest" | grep -o '"version":"[^"]*"' | cut -d '"' -f 4)"
url="$(printf '%s' "$manifest" | grep -o '"url":"[^"]*"' | cut -d '"' -f 4)"
expected="$(printf '%s' "$manifest" | grep -o '"sha512":"[^"]*"' | cut -d '"' -f 4)"
staging="$HOME/.cache/antigravity/staging"
mkdir -p "$staging"
archive="$staging/$(basename "$url")"
curl -fsSL -o "$archive" "$(printf '%s' "$url" | sed 's|^https://|${net}/|')"
actual="$( (sha512sum "$archive" 2>/dev/null || shasum -a 512 "$archive") | cut -d ' ' -f 1)"
[ "$actual" = "$expected" ] || { rm -f "$archive"; echo "Checksum verification failed" >&2; exit 1; }
tar -xzf "$archive" -C "$staging"
printf '%s' "$version" > "$staging/agy.version"
"$staging/agy" install
rm -f "$archive" "$staging/agy" "$staging/agy.version"
`;
}
