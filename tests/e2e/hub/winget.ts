import { publishedVersions, type Backends } from '../lib/net/backends';
import { hash, type EmulatorBuilds } from '../lib/net/emulatorBuilds';
import { text, type NetReply, type NetRequest, type NetRoute } from '../lib/net/types';
import { agyBuildUrl } from './installs';
import { zip } from './zip';

/** One WinGet package of an agent: where its installer comes from and what it adds. */
export interface WinGetPackage {
  readonly id: string;
  readonly name: string;
  readonly publisher: string;
  /** winget-pkgs' folder (`manifests/a/Anthropic/ClaudeCode`). */
  readonly folder: string;
  readonly versions: (backends: Backends) => string[];
  readonly installer: (version: string, arch: 'x64' | 'arm64', builds: EmulatorBuilds) => InstallerFields;
}

interface InstallerFields {
  readonly type: 'portable' | 'zip';
  readonly url: string;
  readonly sha256: string;
  readonly command: string;
  /** For a zip: the portable executable inside it. */
  readonly nested?: string;
}

const CODEX_TARGET = { x64: 'x86_64-pc-windows-msvc', arm64: 'aarch64-pc-windows-msvc' } as const;

/** The Codex release asset WinGet installs: a zip of `codex-<target>.exe` on the GitHub release. */
export function codexReleaseZipUrl(version: string, arch: 'x64' | 'arm64'): string {
  return `https://github.com/openai/codex/releases/download/rust-v${version}/codex-${CODEX_TARGET[arch]}.exe.zip`;
}

export function codexReleaseZip(version: string, target: string, builds: EmulatorBuilds): Buffer {
  return zip([{ name: `codex-${target}.exe`, data: builds.forVersion(version).bytes }]);
}

/** The agents' WinGet packages as winget-pkgs has them: Claude Code and the Antigravity CLI portable, Codex a zip. */
export const WINGET_PACKAGES: readonly WinGetPackage[] = [
  {
    id: 'Anthropic.ClaudeCode',
    name: 'Claude Code',
    publisher: 'Anthropic, PBC',
    folder: 'manifests/a/Anthropic/ClaudeCode',
    versions: (backends) => publishedVersions(backends.claude),
    installer: (version, arch, builds) => ({
      type: 'portable',
      url: `https://downloads.claude.ai/claude-code-releases/${version}/win32-${arch}/claude.exe`,
      sha256: builds.forVersion(version).sha256,
      command: 'claude',
    }),
  },
  {
    id: 'OpenAI.Codex',
    name: 'Codex',
    publisher: 'OpenAI',
    folder: 'manifests/o/OpenAI/Codex',
    versions: (backends) => publishedVersions(backends.codex),
    installer: (version, arch, builds) => ({
      type: 'zip',
      url: codexReleaseZipUrl(version, arch),
      sha256: hash('sha256', codexReleaseZip(version, CODEX_TARGET[arch], builds)),
      command: 'codex',
      nested: `codex-${CODEX_TARGET[arch]}.exe`,
    }),
  },
  {
    id: 'Google.AntigravityCLI',
    name: 'Antigravity CLI',
    publisher: 'Google LLC',
    folder: 'manifests/g/Google/AntigravityCLI',
    versions: (backends) => publishedVersions(backends.agy),
    installer: (version, arch, builds) => ({
      type: 'portable',
      url: agyBuildUrl(version, 'windows', arch),
      sha256: builds.forVersion(version).sha256,
      command: 'agy',
    }),
  },
];

/** winget-pkgs' installer manifest of a version (`<id>.installer.yaml`), as the versions page reads it for agy. */
export function installerManifest(pkg: WinGetPackage, version: string, builds: EmulatorBuilds): string {
  return [
    '# Created with the end-to-end harness (a copy of winget-pkgs)',
    `PackageIdentifier: ${pkg.id}`,
    `PackageVersion: ${version}`,
    ...installersYaml(pkg, version, builds),
    'ManifestType: installer',
    'ManifestVersion: 1.10.0',
    '',
  ].join('\n');
}

/**
 * WinGet's community source on its CDN (`cdn.winget.microsoft.com/cache`), as the WinGet stand-in reads it: a package's
 * version list (`packages/<id>/versionData.mszyml`: `vD` entries of version `v` and manifest path `rP`) and each
 * version's merged manifest at that path. The real source syncs an index (`source2.msix`) first, puts a hash in both
 * paths and compresses the version list; here both lists are plain YAML.
 */
export function wingetRoutes(backends: () => Backends, builds: EmulatorBuilds): NetRoute {
  return (request: NetRequest): NetReply | null => {
    if (request.host !== 'cdn.winget.microsoft.com' || request.method !== 'GET') return null;

    const list = /^\/cache\/packages\/([^/]+)\/versionData\.mszyml$/.exec(request.path);
    if (list) {
      const pkg = WINGET_PACKAGES.find((candidate) => candidate.id === list[1]);
      if (!pkg) return text('Not found', 404);
      const lines = ['sV: 1.0', 'vD:'];
      for (const version of pkg.versions(backends())) {
        lines.push(`- v: ${version}`, `  rP: ${pkg.folder}/${version}/${pkg.id}.merged.yaml`,
          `  s256H: ${hash('sha256', Buffer.from(mergedManifest(pkg, version, builds)))}`);
      }
      return text(lines.join('\n') + '\n', 200, 'application/x-yaml');
    }

    const merged = /^\/cache\/(manifests\/.+)\/([^/]+)\/([^/]+)\.merged\.yaml$/.exec(request.path);
    if (merged) {
      const pkg = WINGET_PACKAGES.find((candidate) => candidate.folder === merged[1] && candidate.id === merged[3]);
      if (!pkg || !pkg.versions(backends()).includes(merged[2])) return text('Not found', 404);
      return text(mergedManifest(pkg, merged[2], builds), 200, 'application/x-yaml');
    }
    return null;
  };
}

function mergedManifest(pkg: WinGetPackage, version: string, builds: EmulatorBuilds): string {
  return [
    `PackageIdentifier: ${pkg.id}`,
    `PackageVersion: ${version}`,
    `PackageName: ${pkg.name}`,
    `Publisher: ${pkg.publisher}`,
    'License: Proprietary',
    `ShortDescription: ${pkg.name}`,
    ...installersYaml(pkg, version, builds),
    'ManifestType: merged',
    'ManifestVersion: 1.10.0',
    '',
  ].join('\n');
}

function installersYaml(pkg: WinGetPackage, version: string, builds: EmulatorBuilds): string[] {
  const lines = ['Installers:'];
  for (const arch of ['x64', 'arm64'] as const) {
    const installer = pkg.installer(version, arch, builds);
    lines.push(`- Architecture: ${arch}`, `  InstallerType: ${installer.type}`);
    if (installer.nested) {
      lines.push('  NestedInstallerType: portable', '  NestedInstallerFiles:',
        `  - RelativeFilePath: ${installer.nested}`, `    PortableCommandAlias: ${installer.command}`);
    } else {
      lines.push('  Commands:', `  - ${installer.command}`);
    }
    lines.push(`  InstallerUrl: ${installer.url}`, `  InstallerSha256: ${installer.sha256.toUpperCase()}`);
  }
  return lines;
}
