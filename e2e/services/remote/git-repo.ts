import { spawnSync } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { hostGit } from './remote-tools';

/** A made-up identity and no global or system configuration: the tests' git runs the same on every machine. */
const IDENTITY = {
  GIT_AUTHOR_NAME: 'Test User', GIT_AUTHOR_EMAIL: 'user@example.invalid',
  GIT_COMMITTER_NAME: 'Test User', GIT_COMMITTER_EMAIL: 'user@example.invalid',
  GIT_CONFIG_GLOBAL: path.join(__dirname, 'no-such-gitconfig'), GIT_CONFIG_NOSYSTEM: '1',
};

/** git in a folder (a repository here, or a fake server's copy on this disk); its output, trimmed; throws when it fails. */
export function git(folder: string, ...args: string[]): string {
  const result = spawnSync(hostGit(), args, { cwd: folder, encoding: 'utf8', env: { ...process.env, ...IDENTITY } });
  if (result.status !== 0) throw new Error(`git ${args.join(' ')}: ${result.stderr}`);
  return result.stdout.trim();
}

/** git's output, or null when it fails (a copy that is not a repository yet). */
export function tryGit(folder: string, ...args: string[]): string | null {
  try {
    return git(folder, ...args);
  } catch {
    return null;
  }
}

export interface RepositoryOptions {
  /**
   * Text files written with CRLF endings into a repository that stores them as LF (`core.autocrlf=true`, as Git for
   * Windows sets it): the review's line-ending question. Otherwise LF, `core.autocrlf=false`.
   */
  readonly crlf?: boolean;
}

/**
 * A repository on branch `main` with the files given (relative path → text; `\n` ends lines) committed as "first",
 * its own line-ending setting in its config (a sandbox has no global one).
 */
export function makeRepository(folder: string, files: Readonly<Record<string, string>>, options: RepositoryOptions = {}): void {
  fs.mkdirSync(folder, { recursive: true });
  git(folder, 'init', '-q', '-b', 'main');
  git(folder, 'config', 'core.autocrlf', options.crlf ? 'true' : 'false');
  for (const [name, text] of Object.entries(files)) {
    const file = path.join(folder, ...name.split('/'));
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(file, options.crlf ? text.replace(/\r?\n/g, '\r\n') : text);
  }
  git(folder, 'add', '-A');
  git(folder, 'commit', '-q', '-m', 'first');
}

/** A file's text, or null while there is no file there (nothing, or a folder). */
export function readIfThere(file: string): string | null {
  return fs.existsSync(file) && fs.statSync(file).isFile() ? fs.readFileSync(file, 'utf8') : null;
}
