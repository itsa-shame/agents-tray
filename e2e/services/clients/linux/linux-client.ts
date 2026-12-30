import * as path from 'node:path';
import type { AgentName } from '../../agents/agent-spec';
import type { Sandbox } from '../../sandbox/sandbox';
import { shellScriptCommand } from '../install-scripts';
import { cliBesideApp, testBuildExecutable } from '../test-build';
import { TrayClient } from '../tray-client';
import type { ClientTarget, DataFolders, LaunchOptions } from '../types';

/**
 * The Linux client (frontend/linux: Python on GTK 4 and libadwaita, its test engine in `agents_toolkit/testengine`): a
 * StatusNotifierItem tray icon, its terminal app setting, `xdg-terminal-exec` (preferred when on PATH) for agents, no
 * OS package manager after npm. Its terminals start the CLI with
 * no shell, so `run` takes `--cwd`. The test build is the app folder `scripts/build-app.mjs` stages into
 * `e2e/.build/linux-app` (`scripts/stage-linux-client.sh --test-engine`): the `agents-toolkit` launcher, the package, and
 * the test builds of the CLI and the backend beside them.
 */
export const linuxClient: ClientTarget = {
  os: 'linux',
  head: 'frontend/linux (Python, GTK 4)',
  tray: 'status-notifier',
  globalHotkeys: false,
  settingsPages: [
    'Appearance', 'Language', 'Tiles', 'System',
    'Agents', 'Subscriptions', 'Versions', 'Configurations', 'Telemetry', 'Memory', 'Toolkit', 'Mcp', 'Machines',
    'Launch', 'Method', 'Folders', 'TerminalApp',
    'History',
  ],
  osInstallMethod: null,
  knownIssues: {},
  shellTools: { names: ['xdg-terminal-exec'], absolute: {} },

  executable: () => testBuildExecutable('e2e', '.build', 'linux-app', 'agents-toolkit'),
  cli: () => cliBesideApp(linuxClient.executable(), 'agents-toolkit-cli'),
  dataFolder: (folders: DataFolders) => path.join(folders.xdgData, 'AgentsToolkit'),
  prepare: () => undefined,
  launch: (sandbox: Sandbox, options: LaunchOptions) => TrayClient.launch(linuxClient, sandbox, options),
  runArguments: (folder: string, ...rest: string[]) => ['run', '--cwd', folder, ...rest],
  installScriptCommand: (hubUrl: string, agent: AgentName) => shellScriptCommand(hubUrl, agent),
};
