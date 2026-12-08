// Agents Tray Launcher: runs the tray's launch requests in this window's integrated terminal.
// The contract (docs/protocol/ide-helpers.md): the tray writes <data>/ide/requests/<id>.json and opens the folder in
// this app; the window whose folder it is claims the request by renaming it, opens a terminal running its command and
// deletes it. <data>/ide/focus/<id>.json asks the window that runs a launch to show its terminal.
'use strict';

const vscode = require('vscode');
const fs = require('fs');
const os = require('os');
const path = require('path');

const CONTRACT = 1;
const POLL_MS = 1000;
const REQUEST_MAX_AGE_MS = 3 * 60 * 1000;
const FOCUS_MAX_AGE_MS = 10 * 1000;
const CLI_NAMES = new Set(['agents-tray-cli', 'agents-tray-cli.exe']);
const APP_IDS = new Map([
  ['Visual Studio Code', 'vscode'],
  ['Visual Studio Code - Insiders', 'vscode-insiders'],
  ['VSCodium', 'vscodium'],
  ['Cursor', 'cursor'],
]);

/** The launches this window runs, by request id. */
const terminals = new Map();

/** The tray's data folder: AGENTS_TRAY_DATA when the tray set it, else its place per OS (Core's AppPaths). */
function dataFolder() {
  if (process.env.AGENTS_TRAY_DATA) return process.env.AGENTS_TRAY_DATA;
  const home = os.homedir();
  if (process.platform === 'win32') {
    return path.join(process.env.LOCALAPPDATA || path.join(home, 'AppData', 'Local'), 'AgentsTray');
  }
  if (process.platform === 'darwin') return path.join(home, 'Library', 'Application Support', 'AgentsTray');
  const xdg = process.env.XDG_DATA_HOME;
  return path.join(xdg && path.isAbsolute(xdg) ? xdg : path.join(home, '.local', 'share'), 'AgentsTray');
}

function samePath(a, b) {
  const norm = (p) => {
    const resolved = path.resolve(p).replace(/[\\/]+$/, '');
    return process.platform === 'win32' || process.platform === 'darwin' ? resolved.toLowerCase() : resolved;
  };
  return norm(a) === norm(b);
}

function ownsFolder(folder) {
  return (vscode.workspace.workspaceFolders || [])
    .some((f) => f.uri.scheme === 'file' && samePath(f.uri.fsPath, folder));
}

function readJson(file) {
  try {
    return JSON.parse(fs.readFileSync(file, 'utf8'));
  } catch {
    return null;
  }
}

function listJson(folder) {
  try {
    return fs.readdirSync(folder).filter((name) => name.endsWith('.json'));
  } catch {
    return [];
  }
}

function age(request) {
  const created = Date.parse(request.created);
  return Number.isNaN(created) ? Infinity : Date.now() - created;
}

/** Only the tray's own CLI with `run`: a request file cannot make the window run anything else. */
function isTrayRun(command) {
  return Array.isArray(command) && command.length >= 2 && command.every((part) => typeof part === 'string')
    && path.isAbsolute(command[0]) && CLI_NAMES.has(path.basename(command[0]).toLowerCase()) && command[1] === 'run';
}

function start(request) {
  const terminal = vscode.window.createTerminal({
    name: request.title || 'Agent',
    shellPath: request.command[0],
    shellArgs: request.command.slice(1),
    cwd: request.folder,
    iconPath: new vscode.ThemeIcon('hubot'),
  });
  terminals.set(request.id, terminal);
  terminal.show(false);
}

function takeRequests(appId, folder) {
  for (const name of listJson(folder)) {
    const file = path.join(folder, name);
    const request = readJson(file);
    if (!request || request.version > CONTRACT || request.app !== appId) continue;
    if (age(request) > REQUEST_MAX_AGE_MS || !ownsFolder(request.folder)) continue;
    if (!isTrayRun(request.command)) {
      vscode.window.showErrorMessage(`Agents Tray: a launch request that is not the tray's own was skipped (${name}).`);
      continue;
    }

    const claimed = file.replace(/\.json$/, '.claimed');
    try {
      fs.renameSync(file, claimed);
    } catch {
      continue; // another window took it
    }

    try {
      start(request);
    } catch (error) {
      vscode.window.showErrorMessage(`Agents Tray: the agent did not start: ${error.message}`);
    } finally {
      fs.rmSync(claimed, { force: true });
    }
  }
}

function takeFocus(folder) {
  for (const name of listJson(folder)) {
    const file = path.join(folder, name);
    const request = readJson(file);
    if (!request) continue;
    if (age(request) > FOCUS_MAX_AGE_MS) {
      fs.rmSync(file, { force: true });
      continue;
    }

    const terminal = terminals.get(request.id);
    if (!terminal) continue;
    fs.rmSync(file, { force: true });
    terminal.show(false);
  }
}

function activate(context) {
  const appId = APP_IDS.get(vscode.env.appName);
  if (!appId) return;

  const ide = path.join(dataFolder(), 'ide');
  const tick = () => {
    takeRequests(appId, path.join(ide, 'requests'));
    takeFocus(path.join(ide, 'focus'));
  };
  const timer = setInterval(tick, POLL_MS);
  context.subscriptions.push({ dispose: () => clearInterval(timer) });
  context.subscriptions.push(vscode.window.onDidCloseTerminal((closed) => {
    for (const [id, terminal] of terminals) if (terminal === closed) terminals.delete(id);
  }));
  tick();
}

function deactivate() {}

module.exports = { activate, deactivate };
