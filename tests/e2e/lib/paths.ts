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

export function requireFile(file: string, hint: string): string {
  if (!fs.existsSync(file)) throw new Error(`${file} does not exist. ${hint}`);
  return file;
}
