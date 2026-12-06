import * as fs from 'node:fs';
import * as path from 'node:path';
import { builtCli, isMac, isWindows, sandboxEmulatorExecutable, trayCli } from '../../helpers/paths';
import type { Sandbox } from './sandbox';

/** macOS' tools the app starts by absolute path; sandbox.json maps them to the stand-ins in the sandbox's `bin`. */
export const MAC_TOOLS: Readonly<Record<string, string>> = { osascript: '/usr/bin/osascript', security: '/usr/bin/security' };

/**
 * The machine's programs the app drives, as copies of the sandbox emulator in the sandbox's `bin`: the terminal
 * (`wt.exe` on Windows, `xdg-terminal-exec` on Linux — both first on PATH —, `osascript` for Terminal.app on macOS)
 * and the key store (`secret-tool` on Linux, `security` on macOS; macOS' two are mapped from their absolute paths in
 * sandbox.json). Returns the files.
 */
export function installShellTools(sandbox: Sandbox): string[] {
  const names = isWindows ? ['wt.exe'] : isMac ? Object.keys(MAC_TOOLS) : ['xdg-terminal-exec', 'secret-tool'];
  const files = names.map((name) => copyExecutable(sandboxEmulatorExecutable(), path.join(sandbox.bin, name)));
  // macOS: the helper the app's bundle would install (a Debug bundle has none).
  if (isMac) files.push(copyExecutable(builtCli(), trayCli(sandbox.dataDir)));
  return files;
}

/** Copies a program into the sandbox unless it is there already (executable outside Windows). */
export function copyExecutable(source: string, file: string): string {
  if (!fs.existsSync(file)) {
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.copyFileSync(source, file);
    if (!isWindows) fs.chmodSync(file, 0o755);
  }
  return file;
}
