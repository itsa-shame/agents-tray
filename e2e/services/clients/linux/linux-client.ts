import * as path from 'node:path';
import type { AgentName } from '../../agents/agent-spec';
import type { Sandbox } from '../../sandbox/sandbox';
import { shellScriptCommand } from '../install-scripts';
import { cliBesideApp, testBuildExecutable } from '../test-build';
import { TrayClient } from '../tray-client';
import type { ClientTarget, DataFolders, LaunchOptions } from '../types';

/**
 * The Linux client (frontend/maui/src/AgentsTray.App.Linux, GTK 4 through MAUI today): a StatusNotifierItem tray icon, its terminal
 * app setting, `xdg-terminal-exec` (preferred when on PATH) for agents, the Secret Service (`secret-tool`) for the
 * token key, no OS package manager after npm. Its terminals start the CLI with no shell, so `run` takes `--cwd`.
 */
export const linuxClient: ClientTarget = {
  os: 'linux',
  head: 'AgentsTray.App.Linux (GTK 4)',
  tray: 'status-notifier',
  globalHotkeys: false,
  settingsPages: [
    'Appearance', 'Language', 'Tiles', 'System',
    'Agents', 'Subscriptions', 'Versions', 'Configurations',
    'Launch', 'Folders', 'TerminalApp',
    'History',
  ],
  tokenProtection: 'aes-gcm-keyring',
  osInstallMethod: null,
  knownIssues: {
    L13: 'KNOWN-ISSUES L13: picking an Antigravity configuration hangs the GTK head.',
  },
  shellTools: { names: ['xdg-terminal-exec', 'secret-tool'], absolute: {} },

  executable: () => testBuildExecutable('frontend', 'maui', 'src', 'AgentsTray.App.Linux', 'bin', 'test-engine', 'Debug', 'net10.0',
    'agents-tray'),
  cli: () => cliBesideApp(linuxClient.executable(), 'agents-tray-cli'),
  dataFolder: (folders: DataFolders) => path.join(folders.xdgData, 'AgentsTray'),
  prepare: () => undefined,
  launch: (sandbox: Sandbox, options: LaunchOptions) => TrayClient.launch(linuxClient, sandbox, options),
  runArguments: (folder: string, ...rest: string[]) => ['run', '--cwd', folder, ...rest],
  installScriptCommand: (hubUrl: string, agent: AgentName) => shellScriptCommand(hubUrl, agent),
};
