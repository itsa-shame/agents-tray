import * as fs from 'node:fs';
import * as path from 'node:path';
import { copyExecutable } from '../../helpers/files';
import { isMac, isWindows, repoRoot, sandboxEmulatorExecutable } from '../../helpers/paths';

const EXE = isWindows ? '.exe' : '';

/** The shared memory's folder in the sandbox's data folder (Core's AppPaths.MemoryDir). */
export function memoryFolder(dataDir: string): string {
  return path.join(dataDir, 'memory');
}

/** The store's configuration, as its `init` wrote it and the tray keeps it (Core's MemoryFiles.ConfigFile). */
export function memoryConfigFile(dataDir: string): string {
  return path.join(memoryFolder(dataDir), 'data', 'config.toml');
}

/**
 * The store's stand-in as the installed pinned build (Core's MemoryFiles: `<data>/memory/<version>/ai-memory`, the
 * marker holding the pinned archive's SHA-256 for this system), read from MemoryRelease.cs: enabling shared memory then
 * downloads nothing and starts the stand-in.
 */
export function installMemoryStore(dataDir: string): void {
  const release = fs.readFileSync(path.join(repoRoot, 'backend', 'src', 'AgentsTray.Core', 'Services', 'Memory', 'Store',
    'MemoryRelease.cs'), 'utf8');
  const version = /Version = "([^"]+)"/.exec(release)?.[1];
  const sha = isWindows
    ? /WindowsSha256 = "([0-9a-f]{64})"/.exec(release)?.[1]
    : new RegExp(`"ai-memory-${isMac ? 'macos' : 'linux'}-${process.arch === 'arm64' ? 'aarch64' : 'x86_64'}\\.tar\\.gz", ` +
      '[0-9_]+,\\s*"([0-9a-f]{64})"').exec(release)?.[1];
  if (!version || !sha) throw new Error('MemoryRelease.cs: no pinned archive for this system');

  const folder = path.join(memoryFolder(dataDir), version);
  copyExecutable(sandboxEmulatorExecutable(), path.join(folder, `ai-memory${EXE}`));
  fs.writeFileSync(path.join(folder, 'installed'), `${sha}\n`);
}
