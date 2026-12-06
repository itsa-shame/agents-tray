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

/**
 * The test build's agents-tray-cli as built: beside the app on Windows and Linux (a Debug build copies it there); on
 * macOS the single-file build scripts/build-app.mjs publishes (a Debug bundle carries no helper), which the harness
 * installs into the sandbox's data folder, where the app's helper setup would put it (`trayCli`).
 */
export function builtCli(): string {
  return isMac
    ? requireFile(path.join(repoRoot, 'tests', 'e2e', '.build', 'cli', 'agents-tray-cli'), 'Build it with `pnpm build:app`.')
    : requireFile(path.join(path.dirname(appExecutable()), isWindows ? 'agents-tray-cli.exe' : 'agents-tray-cli'),
      'The test build has no CLI beside it.');
}

/** The CLI the app in a sandbox runs: the built one, or on macOS its copy in the data folder's bin (AppPaths.BinDir). */
export function trayCli(dataDir: string): string {
  return isMac ? path.join(dataDir, 'bin', 'agents-tray-cli') : builtCli();
}

export function requireFile(file: string, hint: string): string {
  if (!fs.existsSync(file)) throw new Error(`${file} does not exist. ${hint}`);
  return file;
}
