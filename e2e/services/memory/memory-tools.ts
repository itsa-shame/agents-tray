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

/** A page as the store's stand-in keeps it (the sandbox's MemoryStoreEmulator.PageFile), in the default workspace. */
export function memoryPageFile(dataDir: string, project: string, page: string): string {
  return path.join(memoryFolder(dataDir), 'data', 'wiki', 'default', project, ...page.split('/'));
}

/** A note of Claude Code's own memory: the file's name without `.md`, its type and its text. */
export interface ClaudeNote {
  file: string;
  type: 'user' | 'feedback' | 'project' | 'reference';
  description: string;
  body: string;
}

/**
 * Claude Code's own memory for one working folder, as Claude Code leaves it in its configuration folder: the notes
 * and their index under `projects/<folder with dashes>/memory`, and a session file that names the working folder
 * (made here, so the store can be asked for its project). Returns the notes' folder.
 */
export function writeClaudeNotes(claudeDir: string, workingFolder: string, notes: ClaudeNote[]): string {
  fs.mkdirSync(workingFolder, { recursive: true });
  const project = path.join(claudeDir, 'projects', workingFolder.replace(/[^A-Za-z0-9]/g, '-'));
  const memory = path.join(project, 'memory');
  fs.mkdirSync(memory, { recursive: true });
  for (const note of notes) {
    fs.writeFileSync(path.join(memory, `${note.file}.md`),
      `---\nname: ${note.file}\ndescription: ${note.description}\nmetadata:\n  type: ${note.type}\n---\n\n${note.body}\n`);
  }
  fs.writeFileSync(path.join(memory, 'MEMORY.md'),
    notes.map(note => `- [${note.file}](${note.file}.md) — ${note.description}\n`).join(''));
  fs.writeFileSync(path.join(project, '11111111-2222-4333-8444-555555555555.jsonl'),
    `${JSON.stringify({ type: 'user', cwd: workingFolder, sessionId: '11111111-2222-4333-8444-555555555555' })}\n`);
  return memory;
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
