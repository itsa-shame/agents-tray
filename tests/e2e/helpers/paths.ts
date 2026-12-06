import * as fs from 'node:fs';
import * as path from 'node:path';

/** The repository's root, from tests/e2e/helpers. */
export const repoRoot = path.resolve(__dirname, '..', '..', '..');

export const isWindows = process.platform === 'win32';
export const isMac = process.platform === 'darwin';

/**
 * The sandbox's stand-ins as one single-file build (src/AgentsTray.Sandbox; scripts/build-app.mjs publishes it here):
 * copied as claude, codex, agy, wt or winget, it plays that program. The client's own build and CLI: services/clients.
 */
export function sandboxEmulatorExecutable(): string {
  return requireFile(path.join(repoRoot, 'tests', 'e2e', '.build', 'sandbox', isWindows ? 'sandbox-emulator.exe' : 'sandbox-emulator'),
    'Build it with `pnpm build:app`.');
}

export function requireFile(file: string, hint: string): string {
  if (!fs.existsSync(file)) throw new Error(`${file} does not exist. ${hint}`);
  return file;
}
