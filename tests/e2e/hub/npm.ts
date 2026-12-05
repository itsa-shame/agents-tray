import { publishedVersions, type Backends } from '../lib/net/backends';
import { hash, type EmulatorBuilds } from '../lib/net/emulatorBuilds';
import { tarGz } from './tarball';
import { bytes, json, type NetReply, type NetRequest, type NetRoute } from '../lib/net/types';

const REGISTRY = 'https://registry.npmjs.org';
const WINDOWS = process.platform === 'win32';

/** A package the registry publishes: its name, the command its `bin` adds, and its versions and tags from the backends. */
interface Published {
  readonly name: string;
  readonly command: string;
  readonly description: string;
  readonly channel: (backends: Backends) => { versions: string[]; tags: Record<string, string> };
}

const PACKAGES: readonly Published[] = [
  {
    name: '@anthropic-ai/claude-code',
    command: 'claude',
    description: 'Use Claude, Anthropic\'s AI assistant, right from your terminal.',
    channel: (backends) => ({
      versions: publishedVersions(backends.claude),
      tags: { latest: backends.claude.latestVersion, stable: backends.claude.stableVersion },
    }),
  },
  {
    name: '@openai/codex',
    command: 'codex',
    description: 'Lightweight coding agent that runs in your terminal',
    channel: (backends) => ({ versions: publishedVersions(backends.codex), tags: { latest: backends.codex.latestVersion } }),
  },
];

/**
 * The npm registry's copy (`registry.npmjs.org`): a package's document (`GET /<name>`, the scope's slash plain or
 * escaped as `%2f`; the same document for npm's abbreviated and full forms) with each version's tarball, sha1 and
 * sha512 integrity, and the tarballs (`GET /<name>/-/<base>-<version>.tgz`). A tarball holds `package/package.json`
 * and the command as `package/bin/<command>(.exe)`: the emulator build of that version, which npm's shim runs as it
 * runs any program that is no JavaScript. The real packages carry a Node launcher and, for the native binary, a
 * per-platform optional dependency instead.
 */
export function npmRoutes(backends: () => Backends, builds: EmulatorBuilds): NetRoute {
  const tarballs = new Map<string, Buffer>();
  const tarballOf = (published: Published, version: string): Buffer => {
    const key = `${published.name}@${version}`;
    let tarball = tarballs.get(key);
    if (!tarball) {
      tarball = packageTarball(published, version, builds);
      tarballs.set(key, tarball);
    }
    return tarball;
  };

  return (request: NetRequest): NetReply | null => {
    if (request.host !== 'registry.npmjs.org' || request.method !== 'GET') return null;

    const path = decodeURIComponent(request.path);
    const tarball = /^\/(@[^/]+\/[^/]+|[^@/][^/]*)\/-\/([^/]+)-(\d+\.\d+\.\d+)\.tgz$/.exec(path);
    if (tarball) {
      const published = PACKAGES.find((candidate) => candidate.name === tarball[1]);
      if (!published || !published.channel(backends()).versions.includes(tarball[3])) return notFound();
      return bytes(tarballOf(published, tarball[3]), 'application/octet-stream');
    }

    const published = PACKAGES.find((candidate) => path === `/${candidate.name}`);
    if (!published) return notFound();

    const { versions, tags } = published.channel(backends());
    return json({
      name: published.name,
      'dist-tags': tags,
      modified: new Date().toISOString(),
      versions: Object.fromEntries(versions.map((version) => {
        const body = tarballOf(published, version);
        return [version, {
          ...manifest(published, version),
          dist: {
            tarball: `${REGISTRY}/${published.name}/-/${baseName(published)}-${version}.tgz`,
            shasum: hash('sha1', body),
            integrity: `sha512-${hash('sha512', body, 'base64')}`,
            fileCount: 2,
            unpackedSize: builds.forVersion(version).bytes.length,
          },
        }];
      })),
    }, 200, { 'content-type': 'application/vnd.npm.install-v1+json' });
  };
}

function manifest(published: Published, version: string): Record<string, unknown> {
  return {
    name: published.name,
    version,
    description: published.description,
    bin: { [published.command]: binFile(published) },
    engines: { node: '>=18' },
    license: 'SEE LICENSE IN README.md',
  };
}

function packageTarball(published: Published, version: string, builds: EmulatorBuilds): Buffer {
  return tarGz([
    { name: 'package/package.json', data: Buffer.from(JSON.stringify(manifest(published, version), null, 2)) },
    { name: `package/${binFile(published)}`, data: builds.forVersion(version).bytes, mode: 0o755 },
  ], new Date(0));
}

function binFile(published: Published): string {
  return `bin/${published.command}${WINDOWS ? '.exe' : ''}`;
}

/** The tarball's file name without the scope (`claude-code` for `@anthropic-ai/claude-code`). */
function baseName(published: Published): string {
  return published.name.split('/').pop()!;
}

function notFound(): NetReply {
  return json({ error: 'Not found' }, 404);
}
