import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import type { Backends } from './backends';
import { installScripts } from './installScripts';
import { tarGz } from './tarball';
import { json, text, type NetReply, type NetRequest, type NetRoute } from './types';

/** The emulator build every download serves (the agents' binaries are this one executable under their names). */
export interface EmulatorBinary {
  readonly bytes: Buffer;
  readonly sha256: string;
  readonly sha512: string;
}

/** The build id the Antigravity CLI's storage paths carry after the version (`1.5.18-<build>`). */
export const AGY_BUILD = '20261201.1';

export function readEmulator(file: string): EmulatorBinary {
  const bytes = fs.readFileSync(file);
  return { bytes, sha256: sha('sha256', bytes), sha512: sha('sha512', bytes) };
}

/**
 * The agents' own install channels as their installers walk them (docs/testing/harness/agents.md), served from the
 * emulator build:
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
export function installRoutes(backends: () => Backends, emulator: () => EmulatorBinary, hubUrl: string): NetRoute {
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

    if (host === 'downloads.claude.ai') return claudeRelease(path, backends(), emulator);
    if (host === 'releases.openai.com') return codexRelease(path, backends(), emulator);
    if (host.startsWith('antigravity-cli-auto-updater-') && host.endsWith('.run.app')) {
      return agyManifest(path, backends(), emulator);
    }
    if (host === 'storage.googleapis.com' && path.startsWith('/antigravity-public/antigravity-cli/')) {
      return agyBuild(path, emulator);
    }
    return null;
  };
}

function claudeRelease(path: string, backends: Backends, emulator: () => EmulatorBinary): NetReply | null {
  if (path === '/claude-code-releases/stable' || path === '/claude-code-releases/latest') {
    return text(backends.claude.latestVersion);
  }
  const manifest = /^\/claude-code-releases\/([^/]+)\/manifest\.json$/.exec(path);
  if (manifest) {
    const { sha256, bytes } = emulator();
    const platform = { checksum: sha256, size: bytes.length };
    return json({
      version: manifest[1],
      buildDate: new Date().toISOString(),
      platforms: Object.fromEntries(['win32-x64', 'win32-arm64', 'linux-x64', 'linux-arm64', 'darwin-arm64', 'darwin-x64']
        .map((name) => [name, platform])),
    });
  }
  if (/^\/claude-code-releases\/[^/]+\/[a-z0-9-]+\/claude(\.exe)?$/.test(path)) return bytes(emulator().bytes);
  return null;
}

function codexRelease(path: string, backends: Backends, emulator: () => EmulatorBinary): NetReply | null {
  if (path === '/codex/channels/latest') return text(backends.codex.latestVersion);

  const sums = /^\/codex\/releases\/([^/]+)\/codex-package_SHA256SUMS$/.exec(path);
  if (sums) {
    const lines = CODEX_TARGETS.map((target) =>
      `${sha('sha256', codexPackage(target, sums[1], emulator()))}  codex-package-${target}.tar.gz`);
    return text(lines.join('\n') + '\n');
  }
  const archive = /^\/codex\/releases\/([^/]+)\/codex-package-([a-z0-9_-]+)\.tar\.gz$/.exec(path);
  if (archive && CODEX_TARGETS.includes(archive[2])) return bytes(codexPackage(archive[2], archive[1], emulator()));
  return null;
}

const CODEX_TARGETS = ['x86_64-pc-windows-msvc', 'aarch64-pc-windows-msvc', 'x86_64-unknown-linux-musl',
  'aarch64-unknown-linux-musl', 'aarch64-apple-darwin', 'x86_64-apple-darwin'];

/** A Codex package: its manifest and the executable under bin/. Built the same way each time (fixed mtime). */
function codexPackage(target: string, version: string, emulator: EmulatorBinary): Buffer {
  const exe = target.includes('windows') ? 'codex.exe' : 'codex';
  return tarGz([
    { name: 'codex-package.json', data: Buffer.from(JSON.stringify({ name: '@openai/codex', version, target })) },
    { name: `bin/${exe}`, data: emulator.bytes, mode: 0o755 },
    { name: `bin/${exe}.version`, data: Buffer.from(version) },
  ], new Date(0));
}

function agyManifest(path: string, backends: Backends, emulator: () => EmulatorBinary): NetReply | null {
  const match = /^\/manifests\/(windows|darwin|linux)_(amd64|arm64)(_musl)?\.json$/.exec(path);
  if (!match) return null;

  const version = backends.agy.latestVersion;
  const [os, arch] = [match[1], match[2] === 'amd64' ? 'x64' : 'arm64'];
  const file = os === 'windows' ? `cli_windows_${arch}.exe` : `cli_${os === 'darwin' ? 'mac' : 'linux'}_${arch}.tar.gz`;
  const build = os === 'windows' ? emulator().bytes : agyArchive(emulator());
  return json({
    version,
    url: `https://storage.googleapis.com/antigravity-public/antigravity-cli/${version}-${AGY_BUILD}/${os === 'darwin'
      ? 'darwin-arm' : `${os}-${arch}`}/${file}`,
    sha512: sha('sha512', build),
  });
}

function agyBuild(path: string, emulator: () => EmulatorBinary): NetReply | null {
  if (path.endsWith('.exe')) return bytes(emulator().bytes);
  if (path.endsWith('.tar.gz')) return bytes(agyArchive(emulator()));
  return null;
}

function agyArchive(emulator: EmulatorBinary): Buffer {
  return tarGz([{ name: 'agy', data: emulator.bytes, mode: 0o755 }], new Date(0));
}

function redirect(location: string): NetReply {
  return { kind: 'redirect', status: 302, location };
}

function bytes(body: Buffer): NetReply {
  return { kind: 'bytes', status: 200, body };
}

function sha(algorithm: 'sha256' | 'sha512', data: Buffer): string {
  return crypto.createHash(algorithm).update(data).digest('hex');
}
