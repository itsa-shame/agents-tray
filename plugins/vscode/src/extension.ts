// Agents Toolkit Launcher: runs the tray's agents in this window's integrated terminal.
// The contract (docs/protocol/ide-helpers.md): the extension connects to the tray backend's local channel (a named pipe
// on Windows, a Unix socket elsewhere), says ide.attach with this window's folders, and serves the backend's ide.open
// (open an agent's tab), ide.focus (show it) and ide.close (close this window); it reports folder changes (ide.folders)
// and closed tabs (ide.tabClosed). This file only wires VS Code's API and Node's sockets into the logic under core/.
import * as fs from 'fs';
import * as os from 'os';
import * as vscode from 'vscode';
import { appIdFor } from './core/appIds';
import { systemClock } from './core/clock';
import { CLOSE_COMMAND_ENV, CLOSE_WINDOW_COMMAND, LOG_CHANNEL } from './core/constants';
import { backendFolder, dataFolder } from './core/dataFolder';
import { endpointFor } from './core/endpoint';
import { startIdeHelper } from './core/ide/start';
import { connectNode } from './host/nodeTransport';
import { vscodeTerminalHost, vscodeWorkspace } from './host/vscodeHost';

export function activate(context: vscode.ExtensionContext): void {
  const logger = vscode.window.createOutputChannel(LOG_CHANNEL, { log: true });
  context.subscriptions.push(logger);

  const appId = appIdFor(vscode.env.appName);
  if (appId === undefined) {
    logger.info(`${vscode.env.appName} is not a build the tray launches; the extension stays idle.`);
    return;
  }

  const platform = process.platform;
  const data = dataFolder({ env: process.env, platform, homedir: os.homedir(), exists: fs.existsSync });
  const endpoint = endpointFor(backendFolder(data, platform), platform);
  const closeCommand = process.env[CLOSE_COMMAND_ENV] || CLOSE_WINDOW_COMMAND;
  if (closeCommand !== CLOSE_WINDOW_COMMAND) logger.warn(`ide.close runs ${closeCommand} (${CLOSE_COMMAND_ENV}).`);

  const running = startIdeHelper({
    appId,
    platform,
    pid: process.pid,
    pluginVersion: String(context.extension.packageJSON.version),
    ideVersion: vscode.version,
    host: vscodeTerminalHost(closeCommand),
    workspace: vscodeWorkspace(),
    clock: systemClock,
    logger,
    notifyError: (message) => void vscode.window.showErrorMessage(message),
    endpoint,
    connect: () => connectNode(endpoint),
  });
  context.subscriptions.push(running);
  logger.info(`Connecting to the Agents Toolkit backend at ${endpoint} as ${appId}.`);
}

export function deactivate(): void {
  // Everything started in activate is in context.subscriptions, which VS Code disposes.
}
