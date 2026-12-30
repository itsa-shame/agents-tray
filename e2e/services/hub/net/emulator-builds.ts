import * as crypto from 'node:crypto';
import * as fs from 'node:fs';

/** One agent version's binary as the hub serves it, with the hashes its channels publish for it. */
export interface EmulatorBuild {
  readonly version: string;
  readonly bytes: Buffer;
  readonly sha256: string;
  readonly sha512: string;
}

/** The marker the emulator reads its version from (EmulatorVersion in e2e/sandbox/AgentsToolkit.Sandbox). */
const MARKER = '#sandbox-emulator version=';
const VERSION = /^[0-9A-Za-z.+-]{1,40}$/;

/**
 * Every agent download is the emulator build, and each version is told apart the way real builds are: the version is
 * in the file. A build for a version is the emulator's bytes, a little padding (so two versions differ in size, which
 * the app uses to tell a copied Claude launcher's version) and `#sandbox-emulator version=<v>`; the .NET host ignores
 * bytes after its bundle. Builds are made once per version.
 */
export class EmulatorBuilds {
  private plainBytes: Buffer | undefined;
  private readonly builds = new Map<string, EmulatorBuild>();

  constructor(private readonly file: () => string) {}

  forVersion(version: string): EmulatorBuild {
    const known = this.builds.get(version);
    if (known) return known;
    if (!VERSION.test(version)) throw new Error(`Not a version: ${version}`);

    this.plainBytes ??= fs.readFileSync(this.file());
    const bytes = Buffer.concat([this.plainBytes, padding(version), Buffer.from(`${MARKER}${version}\n`, 'ascii')]);
    const build = { version, bytes, sha256: hash('sha256', bytes), sha512: hash('sha512', bytes) };
    this.builds.set(version, build);
    return build;
  }
}

export function hash(algorithm: 'sha1' | 'sha256' | 'sha512', data: Buffer, encoding: 'hex' | 'base64' = 'hex'): string {
  return crypto.createHash(algorithm).update(data).digest(encoding);
}

/** 1–2048 zero bytes, a different count for each version. */
function padding(version: string): Buffer {
  return Buffer.alloc(1 + (crypto.createHash('sha256').update(version).digest().readUInt16BE(0) % 2048));
}
