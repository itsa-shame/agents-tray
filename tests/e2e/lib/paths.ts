import * as fs from 'node:fs';
import * as path from 'node:path';

/** The repository's root, from tests/e2e/lib. */
export const repoRoot = path.resolve(__dirname, '..', '..', '..');

export const isWindows = process.platform === 'win32';
export const isMac = process.platform === 'darwin';

/**
 * The test build's executable: AGENTS_TRAY_E2E_APP when set (a published test build elsewhere), else the Debug
 * test-engine output of this OS's head (bin/test-engine, see Directory.Build.props).
 */
export function appExecutable(): string {
  const override = process.env.AGENTS_TRAY_E2E_APP;
  if (override) return path.resolve(override);

  if (isWindows) {
    return path.join(repoRoot, 'src', 'AgentsTray.App.Windows', 'bin', 'test-engine', 'Debug',
      'net10.0-windows10.0.19041.0', 'win-x64', 'agents-tray.exe');
  }
  if (isMac) {
    return path.join(repoRoot, 'src', 'AgentsTray.App.Mac', 'bin', 'test-engine', 'Debug', 'net10.0-maccatalyst',
      'maccatalyst-arm64', 'Agents Tray.app', 'Contents', 'MacOS', 'agents-tray');
  }
  return path.join(repoRoot, 'src', 'AgentsTray.App.Linux', 'bin', 'test-engine', 'Debug', 'net10.0',
    'agents-tray');
}

/**
 * The sandbox's stand-ins as one single-file build (src/AgentsTray.Sandbox; scripts/build-app.mjs publishes it here):
 * copied as claude, codex, agy, wt or winget, it plays that program.
 */
export function sandboxEmulatorExecutable(): string {
  return requireFile(path.join(repoRoot, 'tests', 'e2e', '.build', 'sandbox', isWindows ? 'sandbox-emulator.exe' : 'sandbox-emulator'),
    'Build it with `pnpm build:app`.');
}

/** agents-tray-cli next to the test build (a Debug build copies it there). */
export function cliExecutable(): string {
  return requireFile(path.join(path.dirname(appExecutable()), isWindows ? 'agents-tray-cli.exe' : 'agents-tray-cli'),
    'The test build has no CLI beside it.');
}

export function requireFile(file: string, hint: string): string {
  if (!fs.existsSync(file)) throw new Error(`${file} does not exist. ${hint}`);
  return file;
}
