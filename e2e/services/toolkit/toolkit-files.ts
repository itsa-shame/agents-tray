import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from '../sandbox/sandbox';

/** The main subscriptions' folders in the sandbox and their ids in the toolkit (`local/<subscription>`). */
export interface MainFolders {
  readonly claude: string;
  readonly codex: string;
}

export function mainFolders(sandbox: Sandbox): MainFolders {
  return { claude: path.join(sandbox.home, '.claude'), codex: path.join(sandbox.home, '.codex') };
}

/** A skill's SKILL.md in an agent's folder (Claude and Codex keep skills in `skills/<name>/`). */
export function skillFile(folder: string, name: string): string {
  return path.join(folder, 'skills', name, 'SKILL.md');
}

/** Writes a skill with its frontmatter and the text under it. */
export function writeSkill(folder: string, name: string, body: string, description = `The ${name} skill`): void {
  const file = skillFile(folder, name);
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, `---\nname: ${name}\ndescription: ${description}\n---\n\n${body}\n`);
}

/** The skill's text, or null when it is not there. */
export function readSkill(folder: string, name: string): string | null {
  const file = skillFile(folder, name);
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : null;
}

export function removeSkill(folder: string, name: string): void {
  fs.rmSync(path.join(folder, 'skills', name), { recursive: true, force: true });
}

/** The skills' names in a folder, sorted. */
export function skillNames(folder: string): string[] {
  const skills = path.join(folder, 'skills');
  return fs.existsSync(skills)
    ? fs.readdirSync(skills, { withFileTypes: true }).filter((entry) => entry.isDirectory() && !entry.name.startsWith('.'))
      .map((entry) => entry.name).sort()
    : [];
}

/** Adds a stdio MCP server to the main Claude subscription (`mcpServers` of `<home>/.claude.json`). */
export function addClaudeServer(sandbox: Sandbox, name: string, command: string, args: string[]): void {
  const file = path.join(sandbox.home, '.claude.json');
  const config = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) as Record<string, unknown> : {};
  const servers = (config.mcpServers ?? {}) as Record<string, unknown>;
  const updated = { ...config, mcpServers: { ...servers, [name]: { type: 'stdio', command, args } } };
  fs.writeFileSync(file, JSON.stringify(updated, null, 2));
}

/** Sets the variables of an MCP server of the main Claude subscription (`env` of its `mcpServers` entry). */
export function setClaudeServerEnv(sandbox: Sandbox, name: string, env: Readonly<Record<string, string>>): void {
  const file = path.join(sandbox.home, '.claude.json');
  const config = JSON.parse(fs.readFileSync(file, 'utf8')) as Record<string, unknown>;
  const servers = (config.mcpServers ?? {}) as Record<string, Record<string, unknown>>;
  const server = servers[name];
  if (!server) throw new Error(`No MCP server ${name} in ${file}.`);
  const updated = { ...config, mcpServers: { ...servers, [name]: { ...server, env: { ...env } } } };
  fs.writeFileSync(file, JSON.stringify(updated, null, 2));
}

/** The main Codex subscription's `config.toml`, empty when there is none. */
export function codexConfig(sandbox: Sandbox): string {
  const file = path.join(sandbox.home, '.codex', 'config.toml');
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '';
}

/** The toolkit's backups of its passes (`<data>/sync-backups/toolkit-<when>/<folder>/`), the folders' names. */
export function backupFolders(sandbox: Sandbox): string[] {
  const root = path.join(sandbox.dataDir, 'sync-backups');
  if (!fs.existsSync(root)) return [];
  return fs.readdirSync(root).filter((name) => name.startsWith('toolkit-'))
    .flatMap((pass) => fs.readdirSync(path.join(root, pass)).map((folder) => path.join(root, pass, folder)));
}
