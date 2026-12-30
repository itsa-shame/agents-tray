import * as fs from 'node:fs';
import * as path from 'node:path';
import { isWindows, sandboxEmulatorExecutable } from '../../helpers/paths';
import { runFolder, type Sandbox } from './sandbox';

/** Package managers the harness can put into a sandbox: the real npm, and WinGet played by the sandbox emulator. */
export type ToolName = 'npm' | 'winget';

/** The Node.js the harness runs on: its folder holds node and the npm it ships with. */
const HOST_NODE = isWindows ? path.dirname(process.execPath) : path.dirname(path.dirname(process.execPath));

interface ToolFolders {
  readonly programFiles: string;
  readonly appData: string;
  readonly localAppData: string;
  readonly home: string;
}

/**
 * Where each tool lives, as on a usual machine. npm: Node.js in `<programs>\nodejs` with npm beside it and the global
 * prefix `%APPDATA%\npm` on Windows; `<programs>/nodejs/bin` and the prefix `~/.npm-global` elsewhere. WinGet: the App
 * Installer's alias in `%LOCALAPPDATA%\Microsoft\WindowsApps`, its links in `…\WinGet\Links`. The PATH entries are
 * what those installers add.
 */
export function toolLayout(tool: ToolName, folders: ToolFolders): { executable: string; path: string[] } {
  if (tool === 'winget') {
    if (!isWindows) throw new Error('WinGet exists on Windows only.');
    const apps = path.join(folders.localAppData, 'Microsoft', 'WindowsApps');
    return { executable: path.join(apps, 'winget.exe'),
      path: [apps, path.join(folders.localAppData, 'Microsoft', 'WinGet', 'Links')] };
  }

  const nodejs = nodeFolder(folders);
  return isWindows
    ? { executable: path.join(nodejs, 'npm.cmd'), path: [nodejs, npmPrefix(folders)] }
    : { executable: path.join(nodejs, 'bin', 'npm'), path: [path.join(nodejs, 'bin'), path.join(npmPrefix(folders), 'bin')] };
}

/**
 * Puts each tool the sandbox was made with in place. npm is the real one: a copy of the harness's Node.js and its npm
 * (made once per run; `<programs>\nodejs` is a junction to it), set up by the sandbox's `~/.npmrc` to use the hub as its
 * registry (`<hub>net/registry.npmjs.org/`), the sandbox's prefix, and no update check; its cache and logs go to the
 * sandbox's app data, as npm's defaults do. WinGet is the sandbox emulator copied as `winget.exe`.
 */
export function installTools(sandbox: Sandbox): void {
  for (const tool of sandbox.tools) {
    if (tool === 'winget') {
      const { executable } = toolLayout(tool, sandbox);
      fs.mkdirSync(path.dirname(executable), { recursive: true });
      fs.copyFileSync(sandboxEmulatorExecutable(), executable);
      continue;
    }

    const hub = sandbox.env.AGENTS_TOOLKIT_HUB;
    if (!hub) throw new Error('npm in a sandbox needs the hub as its registry.');
    const nodejs = nodeFolder(sandbox);
    fs.mkdirSync(path.dirname(nodejs), { recursive: true });
    fs.symlinkSync(nodeCopy(), nodejs, isWindows ? 'junction' : 'dir');
    fs.writeFileSync(path.join(sandbox.home, '.npmrc'), [
      '; the end-to-end harness: the hub is the registry, the sandbox the prefix',
      `registry=${hub}net/registry.npmjs.org/`,
      `prefix=${npmPrefix(sandbox)}`,
      'update-notifier=false',
      '',
    ].join('\n'));
  }
}

/** The tool's executable in the sandbox, as the app finds it (`npm.cmd`, `winget.exe` on Windows). */
export function toolExecutable(sandbox: Sandbox, tool: ToolName): string {
  if (!sandbox.tools.includes(tool)) throw new Error(`The sandbox has no ${tool}; add it with test.use({ tools: ['${tool}'] }).`);
  return toolLayout(tool, sandbox).executable;
}

/** How the harness runs a tool itself: winget directly; npm as the sandbox's node with npm's own script (no shell). */
export function toolCommand(sandbox: Sandbox, tool: ToolName): { program: string; args: string[] } {
  if (tool === 'winget') return { program: toolExecutable(sandbox, tool), args: [] };

  toolExecutable(sandbox, tool);
  const nodejs = nodeFolder(sandbox);
  return isWindows
    ? { program: path.join(nodejs, 'node.exe'), args: [path.join(nodejs, 'node_modules', 'npm', 'bin', 'npm-cli.js')] }
    : { program: path.join(nodejs, 'bin', 'node'),
      args: [path.join(nodejs, 'lib', 'node_modules', 'npm', 'bin', 'npm-cli.js')] };
}

function nodeFolder(folders: ToolFolders): string {
  return path.join(folders.programFiles, 'nodejs');
}

function npmPrefix(folders: ToolFolders): string {
  return isWindows ? path.join(folders.appData, 'npm') : path.join(folders.home, '.npm-global');
}

/**
 * This run's copy of Node.js and npm, so a sandbox sees nothing else of the machine's Node folder (packages a person
 * installed into it would otherwise show up as installs).
 */
function nodeCopy(): string {
  const copy = runFolder('nodejs');
  if (fs.existsSync(path.join(copy, '.complete'))) return copy;

  const required = isWindows
    ? ['node.exe', 'npm.cmd', path.join('node_modules', 'npm')]
    : [path.join('bin', 'node'), path.join('lib', 'node_modules', 'npm')];
  const optional = isWindows ? ['npm', 'npm.ps1', 'npx', 'npx.cmd', 'npx.ps1'] : [];
  for (const part of [...required, ...optional]) {
    const source = path.join(HOST_NODE, part);
    if (!fs.existsSync(source)) {
      if (optional.includes(part)) continue;
      throw new Error(`${source} does not exist: npm in the sandbox copies the Node.js the tests run on.`);
    }
    fs.cpSync(source, path.join(copy, part), { recursive: true });
  }
  if (!isWindows) {
    fs.symlinkSync(path.join('..', 'lib', 'node_modules', 'npm', 'bin', 'npm-cli.js'), path.join(copy, 'bin', 'npm'));
  }
  fs.writeFileSync(path.join(copy, '.complete'), '');
  return copy;
}
