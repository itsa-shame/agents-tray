import type { Backends } from '../lib/net/backends';
import { hash, type EmulatorBuilds } from '../lib/net/emulatorBuilds';
import { installScripts } from './installScripts';
import { tarGz } from './tarball';
import { bytes, json, redirect, text, type NetReply, type NetRequest, type NetRoute } from '../lib/net/types';

/** The build id the Antigravity CLI's storage paths carry after the version (`1.5.18-<build>`). */
export const AGY_BUILD = '20261201.1';

/** Where the Antigravity CLI's builds live on Google's storage. */
export const AGY_STORAGE = 'https://storage.googleapis.com/antigravity-public/antigravity-cli';

/**
 * The agents' own install channels as their installers walk them (docs/testing/harness/agents.md), each download a
 * build of the emulator that carries the version asked for (emulatorBuilds.ts):
 * - Claude Code: `claude.ai/install.{ps1,sh}` → 302 → `downloads.claude.ai/claude-code-releases/bootstrap.{ps1,sh}` →
 *   `…/{latest|stable}` (a version) → `…/<version>/manifest.json` (sha256 per platform) →
 *   `…/<version>/<platform>/claude(.exe)`, staged in `~/.claude/downloads`, then `claude install`;
 * - Codex: `chatgpt.com/codex/install.{ps1,sh}` → 302 → `releases.openai.com/codex/install.{ps1,sh}` →
 *   `…/channels/latest` → `…/releases/<version>/codex-package_SHA256SUMS` →
 *   `…/releases/<version>/codex-package-<target>.tar.gz`, unpacked into `CODEX_HOME/packages/standalone`;
 * - Antigravity CLI: `antigravity.google/cli/install.{ps1,sh}` → the updater's `manifests/<platform>.json` (version,
 *   storage URL, sha512) → `storage.googleapis.com/antigravity-public/antigravity-cli/<version>-<build>/<os-arch>/…`,
 *   staged, then `agy install`.
 */
export function installRoutes(backends: () => Backends, builds: EmulatorBuilds, hubUrl: string): NetRoute {
  const scripts = installScripts(hubUrl);
  return (request: NetRequest) => {
    const { host, path, method } = request;
    if (method !== 'GET') return null;

    if (host === 'claude.ai' && /^\/install\.(ps1|sh|cmd)$/.test(path)) {
      return redirect(`https://downloads.claude.ai/claude-code-releases/bootstrap${path.slice('/install'.length)}`);
    }
    if (host === 'chatgpt.com' && /^\/codex\/install\.(ps1|sh)$/.test(path)) {
      return redirect(`https://releases.openai.com${path}`);
    }

    const script = scripts[`${host}${path}`];
    if (script) return text(script, 200, path.endsWith('.ps1') ? 'text/plain; charset=utf-8' : 'text/x-sh');

    if (host === 'downloads.claude.ai') return claudeRelease(path, backends(), builds);
    if (host === 'releases.openai.com') return codexRelease(path, backends(), builds);
    if (host.startsWith('antigravity-cli-auto-updater-') && host.endsWith('.run.app')) {
      return agyManifest(path, backends(), builds);
    }
    if (host === 'storage.googleapis.com' && path.startsWith('/antigravity-public/antigravity-cli/')) {
      return agyDownload(path, builds);
    }
    return null;
  };
}

/** The Claude Code platforms the release bucket has a build for. */
export const CLAUDE_PLATFORMS = ['win32-x64', 'win32-arm64', 'linux-x64', 'linux-arm64', 'darwin-arm64', 'darwin-x64'];

function claudeRelease(path: string, backends: Backends, builds: EmulatorBuilds): NetReply | null {
  if (path === '/claude-code-releases/latest') return text(backends.claude.latestVersion);
  if (path === '/claude-code-releases/stable') return text(backends.claude.stableVersion);

  const manifest = /^\/claude-code-releases\/([^/]+)\/manifest\.json$/.exec(path);
  if (manifest) {
    const build = builds.forVersion(manifest[1]);
    const platform = { checksum: build.sha256, size: build.bytes.length };
    return json({
      version: manifest[1],
      buildDate: new Date().toISOString(),
      platforms: Object.fromEntries(CLAUDE_PLATFORMS.map((name) => [name, platform])),
    });
  }
  const binary = /^\/claude-code-releases\/([^/]+)\/[a-z0-9-]+\/claude(\.exe)?$/.exec(path);
  if (binary) return bytes(builds.forVersion(binary[1]).bytes);
  return null;
}

function codexRelease(path: string, backends: Backends, builds: EmulatorBuilds): NetReply | null {
  if (path === '/codex/channels/latest') return text(backends.codex.latestVersion);

  const sums = /^\/codex\/releases\/([^/]+)\/codex-package_SHA256SUMS$/.exec(path);
  if (sums) {
    const lines = CODEX_TARGETS.map((target) =>
      `${hash('sha256', codexPackage(target, sums[1], builds))}  codex-package-${target}.tar.gz`);
    return text(lines.join('\n') + '\n');
  }
  const archive = /^\/codex\/releases\/([^/]+)\/codex-package-([a-z0-9_-]+)\.tar\.gz$/.exec(path);
  if (archive && CODEX_TARGETS.includes(archive[2])) return bytes(codexPackage(archive[2], archive[1], builds));
  return null;
}

export const CODEX_TARGETS = ['x86_64-pc-windows-msvc', 'aarch64-pc-windows-msvc', 'x86_64-unknown-linux-musl',
  'aarch64-unknown-linux-musl', 'aarch64-apple-darwin', 'x86_64-apple-darwin'];

/** A Codex package: its manifest and the executable under bin/. Built the same way each time (fixed mtime). */
function codexPackage(target: string, version: string, builds: EmulatorBuilds): Buffer {
  const exe = target.includes('windows') ? 'codex.exe' : 'codex';
  return tarGz([
    { name: 'codex-package.json', data: Buffer.from(JSON.stringify({ name: '@openai/codex', version, target })) },
    { name: `bin/${exe}`, data: builds.forVersion(version).bytes, mode: 0o755 },
  ], new Date(0));
}

/** The storage path of an Antigravity CLI build: `<version>-<build>/<os-arch>/<file>`. */
export function agyBuildUrl(version: string, os: 'windows' | 'darwin' | 'linux', arch: 'x64' | 'arm64'): string {
  const file = os === 'windows' ? `cli_windows_${arch}.exe` : `cli_${os === 'darwin' ? 'mac' : 'linux'}_${arch}.tar.gz`;
  return `${AGY_STORAGE}/${version}-${AGY_BUILD}/${os === 'darwin' ? 'darwin-arm' : `${os}-${arch}`}/${file}`;
}

/** The bytes at an Antigravity CLI build's URL: the bare executable on Windows, a tar.gz of `agy` elsewhere. */
export function agyBuildBytes(url: string, builds: EmulatorBuilds): Buffer | null {
  const match = /\/antigravity-cli\/([^/]+?)-[^/-]+\/[^/]+\/([^/]+)$/.exec(url);
  if (!match) return null;
  const build = builds.forVersion(match[1]);
  if (match[2].endsWith('.exe')) return build.bytes;
  if (match[2].endsWith('.tar.gz')) return tarGz([{ name: 'agy', data: build.bytes, mode: 0o755 }], new Date(0));
  return null;
}

function agyManifest(path: string, backends: Backends, builds: EmulatorBuilds): NetReply | null {
  const match = /^\/manifests\/(windows|darwin|linux)_(amd64|arm64)(_musl)?\.json$/.exec(path);
  if (!match) return null;

  const version = backends.agy.latestVersion;
  const url = agyBuildUrl(version, match[1] as 'windows' | 'darwin' | 'linux', match[2] === 'amd64' ? 'x64' : 'arm64');
  return json({ version, url, sha512: hash('sha512', agyBuildBytes(url, builds)!) });
}

function agyDownload(path: string, builds: EmulatorBuilds): NetReply | null {
  const body = agyBuildBytes(`https://storage.googleapis.com${path}`, builds);
  return body ? bytes(body) : null;
}
