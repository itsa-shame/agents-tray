import * as path from 'node:path';
import type { AgentName } from '../../agents/agent-spec';
import type { Sandbox } from '../../sandbox/sandbox';
import { powershellScriptCommand } from '../install-scripts';
import { cliBesideApp, testBuildExecutable } from '../test-build';
import { TrayClient } from '../tray-client';
import type { ClientTarget, DataFolders, LaunchOptions } from '../types';

/** Windows PowerShell, which the client runs install scripts with. */
const POWERSHELL = path.join(process.env.SystemRoot ?? 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0',
  'powershell.exe');

/**
 * The Windows client (frontend/windows/src/AgentsToolkit.WinUI, WinUI 3 without MAUI): its icon in the notification area and a
 * Win32 tray menu, the card as a flyout, Windows Terminal (`wt`) for agents, global shortcuts, DPAPI for tokens, WinGet
 * after npm. Its stand-ins: `wt.exe`, first on PATH.
 */
export const windowsClient: ClientTarget = {
  os: 'windows',
  head: 'AgentsToolkit.WinUI',
  tray: 'notification-area',
  globalHotkeys: true,
  settingsPages: [
    'Appearance', 'Language', 'Tiles', 'System',
    'Agents', 'Subscriptions', 'Versions', 'Configurations', 'Telemetry', 'Memory', 'Toolkit', 'Mcp', 'Machines', 'FolderSync', 'Mutagen',
    'Launch', 'Method', 'Folders', 'Terminal',
    'History', 'Shortcuts',
  ],
  osInstallMethod: { value: 'WinGet', text: 'WinGet', tool: 'winget' },
  knownIssues: {},
  shellTools: { names: ['wt.exe', 'chrome.exe'], absolute: {} },

  executable: () => testBuildExecutable('frontend', 'windows', 'src', 'AgentsToolkit.WinUI', 'bin', 'test-engine',
    process.arch === 'arm64' ? 'ARM64' : 'x64', 'Debug', 'net10.0-windows10.0.19041.0', 'agents-toolkit.exe'),
  cli: () => cliBesideApp(windowsClient.executable(), 'agents-toolkit-cli.exe'),
  dataFolder: (folders: DataFolders) => path.join(folders.localAppData, 'AgentsToolkit'),
  prepare: () => undefined,
  launch: (sandbox: Sandbox, options: LaunchOptions) => TrayClient.launch(windowsClient, sandbox, options),
  runArguments: (_folder: string, ...rest: string[]) => ['run', ...rest],
  installScriptCommand: (hubUrl: string, agent: AgentName) => powershellScriptCommand(POWERSHELL, hubUrl, agent),
};
